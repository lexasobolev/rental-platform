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
    ListingStatus Status);

/// <summary>Full listing page. <see cref="HiddenReason"/> and <see cref="FraudFlags"/> are only filled for the owner and moderators.</summary>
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
    DateTimeOffset UpdatedAt);

/// <summary>Read side (projections straight from the database).</summary>
public interface IListingQueries
{
    Task<IReadOnlyList<ListingCard>> MineAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<Page<ListingCard>> SearchAsync(SearchCriteria criteria, CancellationToken cancellationToken);

    Task<IReadOnlyList<MapPin>> MapPinsAsync(SearchCriteria criteria, int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<ListingCard>> FavoritesAsync(Guid userId, CancellationToken cancellationToken);
}

public sealed class GetListingHandler(IListingRepository repository, IUserDirectory users)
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
        return Result.Success(new ListingView(
            listing.Id,
            listing.OwnerId,
            owner?.DisplayName ?? "Owner",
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
            d.Latitude,
            d.Longitude,
            listing.Photos.Select(p => UploadPhotoHandler.ToDto(listing.Id, p)).ToList(),
            listing.PublishedAt,
            listing.UpdatedAt));
    }
}

public sealed class MyListingsHandler(IListingQueries queries)
{
    public Task<IReadOnlyList<ListingCard>> HandleAsync(Guid ownerId, CancellationToken cancellationToken) =>
        queries.MineAsync(ownerId, cancellationToken);
}
