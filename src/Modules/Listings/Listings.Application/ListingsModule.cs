using RentalPlatform.Listings.Contracts;
using RentalPlatform.Listings.Domain;
using RentalPlatform.SharedKernel;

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
            : new ListingSummary(listing.Id, listing.OwnerId, listing.Details.Title, listing.IsPublic);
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

    public async Task<int> SetOwnerSuspendedAsync(Guid ownerId, bool suspended, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var changed = 0;
        foreach (var listing in await repository.ByOwnerAsync(ownerId, cancellationToken))
        {
            if (suspended == listing.SuspendedAt is null)
            {
                if (suspended)
                {
                    listing.Suspend(now);
                }
                else
                {
                    listing.LiftSuspension(now);
                }

                changed++;
            }
        }

        await repository.SaveChangesAsync(cancellationToken);
        return changed;
    }

    public Task<bool> DeleteAsync(Guid listingId, string reason, CancellationToken cancellationToken) =>
        ChangeAsync(listingId, l => l.Delete(reason, clock.GetUtcNow()), cancellationToken);

    public Task<bool> RestoreAsync(Guid listingId, CancellationToken cancellationToken) =>
        ChangeAsync(listingId, l => l.Restore(clock.GetUtcNow()), cancellationToken);

    public async Task<bool> ApproveAsync(Guid listingId, CancellationToken cancellationToken)
    {
        var listing = await repository.GetAsync(listingId, cancellationToken);
        if (listing is null)
        {
            return false;
        }

        // Already active (perhaps out of search only because the owner is banned): nothing to approve.
        if (listing.Status == ListingStatus.Active)
        {
            return true;
        }

        if (!listing.Approve(clock.GetUtcNow()).IsSuccess)
        {
            return false;
        }

        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<bool> ChangeAsync(Guid listingId, Func<Listing, Result<Unit>> change, CancellationToken cancellationToken)
    {
        var listing = await repository.GetAsync(listingId, cancellationToken);
        if (listing is null || !change(listing).IsSuccess)
        {
            return false;
        }

        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }
}
