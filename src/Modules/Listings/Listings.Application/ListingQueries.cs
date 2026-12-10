using RentalPlatform.Identity.Contracts;
using RentalPlatform.Listings.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Listings.Application;

/// <summary>Compact listing for lists, search results and map popups.</summary>
public sealed record ListingCard(
    Guid Id,
    string Title,
    PropertyType PropertyType,
    Island Island,
    decimal PriceMonthThb,
    int MinStayMonths,
    int Bedrooms,
    IReadOnlyList<Amenities> Amenities,
    double Latitude,
    double Longitude,
    string? CoverPhotoUrl,
    ListingStatus Status,
    PetPolicy PetPolicy,
    DateOnly? AvailableFrom,
    decimal? PreviousPriceMonthThb,
    int? WifiSpeedMbps = null);

/// <summary>Public facts about the owner shown on the listing page.</summary>
public sealed record OwnerCard(Guid Id, string Name, DateTimeOffset MemberSince, int ActiveListings);

/// <summary>
/// Full listing page. <see cref="HiddenReason"/> and <see cref="FraudFlags"/> are only filled for the owner and moderators.
/// Others get coordinates rounded to about 100 m (<see cref="LocationIsApproximate"/>), so the exact house is not exposed.
/// </summary>
public sealed record ListingView(
    Guid Id,
    Guid OwnerId,
    string OwnerName,
    ListingStatus Status,
    string? HiddenReason,
    IReadOnlyList<string> FraudFlags,
    string Title,
    string Description,
    PropertyType PropertyType,
    decimal PriceMonthThb,
    decimal DepositThb,
    int MinStayMonths,
    int Bedrooms,
    int Bathrooms,
    int? AreaM2,
    IReadOnlyList<Amenities> Amenities,
    int? WifiSpeedMbps,
    Island Island,
    double Latitude,
    double Longitude,
    IReadOnlyList<PhotoDto> Photos,
    DateTimeOffset? PublishedAt,
    DateTimeOffset UpdatedAt,
    bool LocationIsApproximate,
    PetPolicy PetPolicy,
    bool Furnished,
    DateOnly? AvailableFrom,
    bool ElectricityIncluded,
    decimal? ElectricityRateThb,
    bool WaterIncluded,
    bool InternetIncluded,
    decimal? PreviousPriceMonthThb,
    OwnerCard Owner,
    ModerationState? Moderation = null);

/// <summary>Moderator-only facts about a listing; null for everyone else.</summary>
public sealed record ModerationState(DateTimeOffset? DeletedAt, string? DeletedReason, DateTimeOffset? SuspendedAt);

/// <summary>Read side (projections straight from the database).</summary>
public interface IListingQueries
{
    Task<IReadOnlyList<ListingCard>> MineAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<int> ActiveCountAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<Page<ListingCard>> SearchAsync(SearchCriteria criteria, CancellationToken cancellationToken);

    Task<IReadOnlyList<MapPin>> MapPinsAsync(SearchCriteria criteria, int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<ListingCard>> FavoritesAsync(Guid userId, CancellationToken cancellationToken);
}

/// <summary>Public precision of coordinates: 3 decimals ≈ 110 m.</summary>
public static class ApproximateLocation
{
    public const int Decimals = 3;

    public static double Round(double coordinate) => Math.Round(coordinate, Decimals);
}

public sealed class GetListingHandler(IListingRepository repository, IListingQueries queries, IUserDirectory users, IPhotoLinks links)
{
    public async Task<Result<ListingView>> HandleAsync(Guid listingId, Viewer viewer, CancellationToken cancellationToken)
    {
        var listing = await repository.GetAsync(listingId, cancellationToken);
        if (listing is null || !viewer.CanSee(listing))
        {
            return AppError.NotFound("Listing not found.");
        }

        var owner = await users.FindAsync(listing.OwnerId, cancellationToken);
        var privileged = viewer.IsModerator || (viewer.UserId is { } id && listing.IsOwnedBy(id));
        var d = listing.Details;
        var activeListings = await queries.ActiveCountAsync(listing.OwnerId, cancellationToken);
        var ownerName = owner?.DisplayName ?? "Owner";
        return Result.Success(new ListingView(
            listing.Id,
            listing.OwnerId,
            ownerName,
            listing.Status,
            privileged ? listing.HiddenReason : null,
            privileged ? listing.FraudFlags : [],
            d.Title,
            d.Description,
            d.PropertyType,
            d.PriceMonthThb,
            d.DepositThb,
            d.MinStayMonths,
            d.Bedrooms,
            d.Bathrooms,
            d.AreaM2,
            AmenityList.FromFlags(d.Amenities),
            d.WifiSpeedMbps,
            d.Island,
            privileged ? d.Latitude : ApproximateLocation.Round(d.Latitude),
            privileged ? d.Longitude : ApproximateLocation.Round(d.Longitude),
            listing.Photos.Select(p => UploadPhotoHandler.ToDto(listing.Id, p, listing.IsPublic ? null : links)).ToList(),
            listing.PublishedAt,
            listing.UpdatedAt,
            !privileged,
            d.PetPolicy,
            d.Furnished,
            d.AvailableFrom,
            d.ElectricityIncluded,
            d.ElectricityRateThb,
            d.WaterIncluded,
            d.InternetIncluded,
            listing.PreviousPriceMonthThb,
            new OwnerCard(listing.OwnerId, ownerName, owner?.CreatedAt ?? listing.CreatedAt, activeListings),
            viewer.IsModerator ? new ModerationState(listing.DeletedAt, listing.DeletedReason, listing.SuspendedAt) : null));
    }
}

public sealed class MyListingsHandler(IListingQueries queries, IPhotoLinks links)
{
    /// <summary>The owner's listings; covers of listings visitors cannot see get signed URLs (see GetPhotoHandler).</summary>
    public async Task<IReadOnlyList<ListingCard>> HandleAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var cards = await queries.MineAsync(ownerId, cancellationToken);
        return cards
            .Select(c => c.Status == ListingStatus.Active || c.CoverPhotoUrl is null ? c : c with { CoverPhotoUrl = PhotoUrls.WithToken(c.CoverPhotoUrl, links) })
            .ToList();
    }
}
