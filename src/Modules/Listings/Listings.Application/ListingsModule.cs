using RentalPlatform.Listings.Contracts;
using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Application;

/// <summary>Implementation of the public contract used by other modules.</summary>
public sealed class ListingsModule(IListingRepository repository, TimeProvider clock) : IListingsModule
{
    public async Task<bool> ListingExistsAsync(Guid listingId, CancellationToken cancellationToken) =>
        await repository.GetAsync(listingId, cancellationToken) is not null;

    public async Task<ListingSummary?> GetSummaryAsync(Guid listingId, CancellationToken cancellationToken)
    {
        var listing = await repository.GetAsync(listingId, cancellationToken);
        return listing is null
            ? null
            : new ListingSummary(listing.Id, listing.OwnerId, listing.Details.Title, listing.Status == ListingStatus.Active);
    }

    public async Task<bool> HideAsync(Guid listingId, string reason, CancellationToken cancellationToken)
    {
        var listing = await repository.GetAsync(listingId, cancellationToken);
        if (listing is null || !listing.Hide(reason, clock.GetUtcNow()).IsSuccess)
        {
            return false;
        }

        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ApproveAsync(Guid listingId, CancellationToken cancellationToken)
    {
        var listing = await repository.GetAsync(listingId, cancellationToken);
        if (listing is null || !listing.Approve(clock.GetUtcNow()).IsSuccess)
        {
            return false;
        }

        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }
}
