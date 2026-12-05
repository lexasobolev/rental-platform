namespace RentalPlatform.Listings.Domain;

/// <summary>Facts about other listings that the fraud rules need; gathered by the repository.</summary>
public sealed record FraudContext(
    IReadOnlyList<decimal> ComparablePrices,
    bool PhotoUsedByAnotherOwner,
    bool SameTitleNearbyByAnotherOwner);

/// <summary>
/// Signals that a listing may be a scam. Any signal sends the listing to moderation instead of publishing it.
/// </summary>
public static class FraudRules
{
    /// <summary>Comparable listings needed before the price rule applies (a median of 2 prices means little).</summary>
    public const int MinComparables = 5;

    public const decimal SuspiciousPriceRatio = 0.5m;

    public const string PriceTooLow = "price_below_half_of_median";
    public const string DuplicatePhoto = "photo_used_by_another_owner";
    public const string DuplicateListing = "same_title_nearby_by_another_owner";

    public static IReadOnlyList<string> Evaluate(ListingDetails details, FraudContext context)
    {
        var flags = new List<string>();

        if (context.ComparablePrices.Count >= MinComparables
            && details.PriceMonthThb < Median(context.ComparablePrices) * SuspiciousPriceRatio)
        {
            flags.Add(PriceTooLow);
        }

        if (context.PhotoUsedByAnotherOwner)
        {
            flags.Add(DuplicatePhoto);
        }

        if (context.SameTitleNearbyByAnotherOwner)
        {
            flags.Add(DuplicateListing);
        }

        return flags;
    }

    public static decimal Median(IReadOnlyList<decimal> values)
    {
        if (values.Count == 0)
        {
            throw new ArgumentException("Median of an empty list is undefined.", nameof(values));
        }

        var sorted = values.Order().ToArray();
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}
