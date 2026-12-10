using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using RentalPlatform.Listings.Application;
using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Infrastructure;

/// <summary>Settings bound from "Listings:Ai". Without an API key smart search uses the keyword rules only.</summary>
public sealed class SmartSearchOptions
{
    public string? ApiKey { get; set; }

    public string Model { get; set; } = "claude-haiku-5-5";

    public string Endpoint { get; set; } = "https://api.anthropic.com/v1/messages";
}

/// <summary>
/// Asks Claude to fill a fixed tool schema (forced tool use), so the answer is always structured JSON.
/// Any failure returns null and the caller falls back to keyword rules; the user's text is not logged.
/// </summary>
public sealed class ClaudeQueryInterpreter(
    HttpClient http, SmartSearchOptions options, ILogger<ClaudeQueryInterpreter> logger) : IQueryInterpreter
{
    public const string ClientName = "claude";
    private const string ToolName = "set_search_filters";

    public async Task<SearchIntent?> InterpretAsync(string text, DateOnly today, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            return null;
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, options.Endpoint) { Content = JsonContent.Create(Body(text, today)) };
            request.Headers.Add("x-api-key", options.ApiKey);
            request.Headers.Add("anthropic-version", "2023-06-01");
            using var response = await http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Smart search: Claude answered {Status}", (int)response.StatusCode);
                return null;
            }

            using var answer = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(cancellationToken));
            var tool = answer.RootElement.GetProperty("content").EnumerateArray()
                .FirstOrDefault(c => c.GetProperty("type").GetString() == "tool_use");
            return tool.ValueKind == JsonValueKind.Undefined ? null : SearchIntent.FromJson(tool.GetProperty("input"));
        }
        // Any failure of the optional model (network, timeout, odd JSON, out-of-range numbers) falls back to the
        // keyword rules; only the caller's own cancellation propagates.
#pragma warning disable CA1031 // See the comment above: catching everything here is the point.
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(e, "Smart search: Claude call failed, using keyword rules");
            return null;
        }
#pragma warning restore CA1031
    }

    private JsonObject Body(string text, DateOnly today)
    {
        static JsonArray Names<TEnum>()
            where TEnum : struct, Enum => new(Enum.GetNames<TEnum>().Where(n => n is not ("None" or "PetsAllowed")).Select(n => (JsonNode)n).ToArray());

        var properties = new JsonObject
        {
            ["island"] = new JsonObject { ["type"] = "string", ["enum"] = Names<Island>() },
            ["area"] = new JsonObject
            {
                ["type"] = "string",
                ["enum"] = new JsonArray(KnownAreas.All.Select(a => (JsonNode)a.Name).ToArray()),
                ["description"] = "Only when the user names one of these places.",
            },
            ["type"] = new JsonObject { ["type"] = "string", ["enum"] = Names<PropertyType>() },
            ["priceMin"] = new JsonObject { ["type"] = "number", ["description"] = "Monthly rent in THB." },
            ["priceMax"] = new JsonObject { ["type"] = "number", ["description"] = "Monthly rent in THB; '30k' means 30000." },
            ["bedroomsMin"] = new JsonObject { ["type"] = "integer" },
            ["stayMonths"] = new JsonObject { ["type"] = "integer", ["description"] = "How long the user wants to stay." },
            ["amenities"] = new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "string", ["enum"] = Names<Domain.Amenities>() } },
            ["pets"] = new JsonObject { ["type"] = "boolean", ["description"] = "true when the user comes with a pet." },
            ["moveIn"] = new JsonObject { ["type"] = "string", ["description"] = "Move-in date as yyyy-MM-dd, never in the past." },
        };

        return new JsonObject
        {
            ["model"] = options.Model,
            ["max_tokens"] = 300,
            ["system"] = $"You turn a request for a monthly rental on Koh Phangan, Koh Samui or Koh Tao (any language) into search filters. " +
                         $"Today is {today:yyyy-MM-dd}. Fill only what the user actually asked for; leave everything else out.",
            ["tools"] = new JsonArray(new JsonObject
            {
                ["name"] = ToolName,
                ["description"] = "Set the filters of the rental search.",
                ["input_schema"] = new JsonObject { ["type"] = "object", ["properties"] = properties },
            }),
            ["tool_choice"] = new JsonObject { ["type"] = "tool", ["name"] = ToolName },
            ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = text }),
        };
    }
}
