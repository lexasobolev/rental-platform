using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using RentalPlatform.Listings.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Listings.Application;

/// <summary>What a free-text request asks for. Every field is optional; values use the API's own names.</summary>
public sealed record SearchIntent(
    string? Island = null,
    string? Type = null,
    decimal? PriceMin = null,
    decimal? PriceMax = null,
    int? BedroomsMin = null,
    int? StayMonths = null,
    IReadOnlyList<string>? Amenities = null,
    bool? Pets = null,
    DateOnly? MoveIn = null,
    string? Area = null)
{
    /// <summary>
    /// Reads the JSON a language model returned, keeping only values the search understands
    /// (unknown islands, types, amenities and areas are dropped rather than trusted).
    /// </summary>
    public static SearchIntent FromJson(JsonElement json)
    {
        string? Text(string name) => json.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        decimal? Number(string name) => json.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : null;
        string? Known<TEnum>(string? value)
            where TEnum : struct, Enum => Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed) ? parsed.ToString() : null;

        var amenities = json.TryGetProperty("amenities", out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray().Select(a => Known<Domain.Amenities>(a.GetString())).OfType<string>().Where(a => a is not ("None" or "PetsAllowed")).Distinct().ToList()
            : [];
        var pets = json.TryGetProperty("pets", out var p) && p.ValueKind is JsonValueKind.True ? true : (bool?)null;
        DateOnly? moveIn = DateOnly.TryParseExact(Text("moveIn"), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

        return new SearchIntent(
            Known<Island>(Text("island")),
            Known<PropertyType>(Text("type")),
            Positive(Number("priceMin")),
            Positive(Number("priceMax")),
            (int?)Positive(Number("bedroomsMin")),
            (int?)Positive(Number("stayMonths")),
            amenities,
            pets,
            moveIn,
            KnownAreas.Find(Text("area"))?.Name);
    }

    private static decimal? Positive(decimal? value) => value is > 0 ? decimal.Round(value.Value) : null;
}

/// <summary>Turns free text into a <see cref="SearchIntent"/>; returns null when it cannot (no key, timeout, bad answer).</summary>
public interface IQueryInterpreter
{
    Task<SearchIntent?> InterpretAsync(string text, DateOnly today, CancellationToken cancellationToken);
}

/// <summary>Named places people search by; a match narrows the map to about 2–3 km around it.</summary>
public static class KnownAreas
{
    public sealed record Place(string Name, Island Island, double Latitude, double Longitude);

    private const double Radius = 0.025;

    public static readonly IReadOnlyList<Place> All =
    [
        new("Thong Sala", Island.KohPhangan, 9.711, 99.989),
        new("Srithanu", Island.KohPhangan, 9.758, 99.966),
        new("Haad Rin", Island.KohPhangan, 9.676, 100.061),
        new("Chaloklum", Island.KohPhangan, 9.794, 100.022),
        new("Thong Nai Pan", Island.KohPhangan, 9.783, 100.067),
        new("Chaweng", Island.KohSamui, 9.53, 100.061),
        new("Lamai", Island.KohSamui, 9.465, 100.045),
        new("Bophut", Island.KohSamui, 9.556, 100.027),
        new("Maenam", Island.KohSamui, 9.571, 99.996),
        new("Mae Haad", Island.KohTao, 10.09, 99.826),
        new("Sairee", Island.KohTao, 10.1, 99.825),
        new("Chalok Baan Kao", Island.KohTao, 10.067, 99.833),
    ];

    public static Place? Find(string? name) =>
        name is null ? null : All.FirstOrDefault(p => Squash(p.Name) == Squash(name));

    public static string BoundingBox(Place p) => string.Create(
        CultureInfo.InvariantCulture, $"{p.Longitude - Radius},{p.Latitude - Radius},{p.Longitude + Radius},{p.Latitude + Radius}");

    internal static string Squash(string s) => new(s.Where(char.IsLetter).Select(char.ToLowerInvariant).ToArray());
}

/// <summary>The search a text produced, ready to pass to <c>GET /api/listings</c>, and what was understood (for display).</summary>
public sealed record InterpretedSearch(SearchParameters Parameters, string Source, IReadOnlyList<string> Understood);

public sealed class InterpretSearchHandler(IQueryInterpreter ai, TimeProvider clock)
{
    public const int MaxLength = 300;

    /// <summary>Asks the language model first and falls back to keyword rules, so search works without an API key.</summary>
    public async Task<Result<InterpretedSearch>> HandleAsync(string? text, CancellationToken ct)
    {
        var clean = text?.Trim() ?? string.Empty;
        if (clean.Length is 0 or > MaxLength)
        {
            return AppError.Validation($"Describe what you are looking for in 1–{MaxLength} characters.");
        }

        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var intent = await ai.InterpretAsync(clean, today, ct);
        var source = "ai";
        if (intent is null)
        {
            intent = KeywordInterpreter.Interpret(clean, today);
            source = "rules";
        }

        return Result.Success(ToSearch(intent, source));
    }

    public static InterpretedSearch ToSearch(SearchIntent i, string source)
    {
        var place = KnownAreas.Find(i.Area);
        var island = i.Island ?? place?.Island.ToString();
        var amenities = i.Amenities is { Count: > 0 } ? string.Join(',', i.Amenities) : null;
        var parameters = new SearchParameters(
            Island: island,
            Type: i.Type,
            PriceMin: i.PriceMin,
            PriceMax: i.PriceMax,
            StayMonths: i.StayMonths,
            BedroomsMin: i.BedroomsMin,
            Amenities: amenities,
            Bbox: place is null ? null : KnownAreas.BoundingBox(place),
            Pets: i.Pets,
            MoveIn: i.MoveIn);

        var understood = new List<string>();
        void Add(bool when, string what)
        {
            if (when)
            {
                understood.Add(what);
            }
        }

        Add(place is not null, $"near {place?.Name}");
        Add(place is null && island is not null, island!);
        Add(i.Type is not null, i.Type!);
        Add(i.BedroomsMin is not null, FormattableString.Invariant($"{i.BedroomsMin}+ bedrooms"));
        Add(i.PriceMin is not null, FormattableString.Invariant($"from ฿{i.PriceMin:N0}"));
        Add(i.PriceMax is not null, FormattableString.Invariant($"up to ฿{i.PriceMax:N0}"));
        Add(i.StayMonths is not null, FormattableString.Invariant($"{i.StayMonths} months"));
        Add(i.Pets == true, "with a pet");
        Add(i.MoveIn is not null, FormattableString.Invariant($"move in {i.MoveIn:d MMM yyyy}"));
        foreach (var a in i.Amenities ?? [])
        {
            understood.Add(a);
        }

        return new InterpretedSearch(parameters, source, understood);
    }
}

/// <summary>Keyword fallback (English and Russian) used when no language model is configured or it fails.</summary>
public static partial class KeywordInterpreter
{
    private static readonly (string Pattern, string Value)[] Islands =
        [("phangan|пханган|панган", "KohPhangan"), ("samui|самуи", "KohSamui"), ("\\btao\\b|\\bтао\\b", "KohTao")];

    private static readonly (string Pattern, string Value)[] Types =
    [
        ("\\bvilla|вилл", "Villa"), ("bungalow|бунгало", "Bungalow"), ("\\bhouse\\b|\\bдом", "House"),
        ("apartment|condo|flat\\b|квартир|апартамент", "Apartment"), ("studio|студи", "Studio"), ("\\broom\\b|комнат", "Room"),
    ];

    private static readonly (string Pattern, string Value)[] AmenityWords =
    [
        ("pool|бассейн", "Pool"), ("wi-?fi|internet|интернет|вайфай", "Wifi"), ("\\ba/?c\\b|air ?con|кондиц", "AirConditioning"),
        ("sea ?view|ocean view|вид\\w* на мор", "SeaView"), ("kitchen|кухн", "Kitchen"), ("washing|washer|стиральн", "WashingMachine"),
        ("parking|парков", "Parking"), ("workspace|desk|office|рабоч", "Workspace"),
    ];

    private static readonly string[] Months =
        ["jan|январ", "feb|феврал", "mar|март", "apr|апрел", "may|ма[йя]", "jun|июн", "jul|июл", "aug|август", "sep|сентябр", "oct|октябр", "nov|ноябр", "dec|декабр"];

    public static SearchIntent Interpret(string text, DateOnly today)
    {
        var t = text.ToLowerInvariant();
        string? First((string Pattern, string Value)[] options) =>
            options.FirstOrDefault(o => Regex.IsMatch(t, o.Pattern, RegexOptions.None, TimeSpan.FromSeconds(1))).Value;

        var price = PriceMax().Match(t);
        decimal? priceMax = price.Success ? ParseThb(price.Groups["n"].Value, price.Groups["k"].Success) : null;
        var bedrooms = Bedrooms().Match(t);
        var months = StayMonths().Match(t);
        var area = KnownAreas.All.FirstOrDefault(p => KnownAreas.Squash(t).Contains(KnownAreas.Squash(p.Name), StringComparison.Ordinal));

        return new SearchIntent(
            Island: First(Islands),
            Type: First(Types),
            PriceMax: priceMax,
            BedroomsMin: bedrooms.Success ? int.Parse(bedrooms.Groups["n"].Value, CultureInfo.InvariantCulture) : null,
            StayMonths: months.Success ? int.Parse(months.Groups["n"].Value, CultureInfo.InvariantCulture) : null,
            Amenities: AmenityWords.Where(a => Regex.IsMatch(t, a.Pattern, RegexOptions.None, TimeSpan.FromSeconds(1))).Select(a => a.Value).ToList(),
            Pets: Pets().IsMatch(t) ? true : null,
            MoveIn: MoveIn(t, today),
            Area: area?.Name);
    }

    /// <summary>"from January" / "с января" → the 1st of the next such month (this year if still ahead).</summary>
    private static DateOnly? MoveIn(string t, DateOnly today)
    {
        var index = Array.FindIndex(Months, m => Regex.IsMatch(t, $"(from|starting|since|in|с|со|от)\\s+({m})", RegexOptions.None, TimeSpan.FromSeconds(1)));
        if (index < 0)
        {
            return null;
        }

        var date = new DateOnly(today.Year, index + 1, 1);
        return date < new DateOnly(today.Year, today.Month, 1) ? date.AddYears(1) : date;
    }

    private static decimal? ParseThb(string digits, bool thousands)
    {
        var n = decimal.Parse(digits.Replace(" ", string.Empty, StringComparison.Ordinal).Replace(",", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);
        return thousands || n < 1000 ? n * 1000 : n;
    }

    [GeneratedRegex(@"(under|below|max|up to|until|less than|до|не дороже|меньше)\s*(฿|thb)?\s*(?<n>\d[\d ,]*\d|\d)\s*(?<k>k\b|к\b|тыс|thousand)?", RegexOptions.None, 1000)]
    private static partial Regex PriceMax();

    [GeneratedRegex(@"(?<n>[1-6])\s*-?\s*(br\b|bed|bedroom|спал|комнатн)", RegexOptions.None, 1000)]
    private static partial Regex Bedrooms();

    [GeneratedRegex(@"(?<n>\d{1,2})\s*(\+\s*)?(months?|мес)", RegexOptions.None, 1000)]
    private static partial Regex StayMonths();

    [GeneratedRegex(@"\bpets?\b|\bdog|\bcat\b|собак|кошк|кот\b|питом|пёс|пес\b", RegexOptions.None, 1000)]
    private static partial Regex Pets();
}
