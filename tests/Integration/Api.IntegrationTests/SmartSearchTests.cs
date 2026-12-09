using System.Net;
using System.Net.Http.Json;
using RentalPlatform.Api.IntegrationTests.Infrastructure;

namespace RentalPlatform.Api.IntegrationTests;

/// <summary>E13-1: GET /api/listings/interpret without a language model key falls back to keyword rules.</summary>
[Collection(ApiTestGroup.Name)]
public class SmartSearchTests(ApiFactory factory)
{
    private sealed record Parameters(string? Island, string? Type, decimal? PriceMax, int? BedroomsMin, string? Amenities, bool? Pets);

    private sealed record Interpreted(Parameters Parameters, string Source, string[] Understood);

    [Fact]
    public async Task FreeText_IsTurnedIntoFilters_ThatTheSearchAccepts()
    {
        using var client = factory.CreateClient();

        var result = await client.GetFromJsonAsync<Interpreted>(
            "/api/listings/interpret?q=" + Uri.EscapeDataString("2 bedroom villa on Samui with pool under 90k"));

        result!.Source.ShouldBe("rules");
        result.Parameters.ShouldBe(new Parameters("KohSamui", "Villa", 90000, 2, "Pool", null));
        result.Understood.ShouldContain("up to ฿90,000");

        var p = result.Parameters;
        var search = await client.GetAsync(new Uri(
            $"/api/listings?island={p.Island}&type={p.Type}&priceMax={p.PriceMax}&bedroomsMin={p.BedroomsMin}&amenities={p.Amenities}",
            UriKind.Relative));
        search.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EmptyText_IsRejected(string q)
    {
        using var client = factory.CreateClient();
        (await client.GetAsync(new Uri($"/api/listings/interpret?q={q}", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
