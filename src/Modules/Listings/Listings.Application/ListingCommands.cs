using RentalPlatform.Listings.Contracts;
using RentalPlatform.Listings.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Listings.Application;

public enum ListingAction
{
    Publish,
    Pause,
    Resume,
    Archive,
}

/// <summary>Loads a listing for a change by its owner. Other users get "not found" so ids cannot be probed.</summary>
internal static class OwnedListing
{
    public static async Task<Result<Listing>> LoadAsync(IListingRepository repository, Guid listingId, Guid userId, CancellationToken ct)
    {
        var listing = await repository.GetAsync(listingId, ct);
        return listing is null || !listing.IsOwnedBy(userId) || listing.DeletedAt is not null
            ? AppError.NotFound("Listing not found.")
            : Result.Success(listing);
    }
}

public sealed class CreateListingHandler(IListingRepository repository, TimeProvider clock)
{
    public async Task<Result<Guid>> HandleAsync(Guid ownerId, ListingInput input, CancellationToken cancellationToken)
    {
        var details = input.ToDetails();
        if (!details.IsSuccess)
        {
            return details.Error!;
        }

        var listing = Listing.CreateDraft(ownerId, details.Value!, clock.GetUtcNow());
        repository.Add(listing);
        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success(listing.Id);
    }
}

public sealed class UpdateListingHandler(IListingRepository repository, TimeProvider clock)
{
    public async Task<Result<Unit>> HandleAsync(Guid userId, Guid listingId, ListingInput input, CancellationToken cancellationToken)
    {
        var details = input.ToDetails();
        if (!details.IsSuccess)
        {
            return details.Error!;
        }

        var listing = await OwnedListing.LoadAsync(repository, listingId, userId, cancellationToken);
        if (!listing.IsSuccess)
        {
            return listing.Error!;
        }

        var updated = listing.Value!.Update(details.Value!, clock.GetUtcNow());
        if (updated.IsSuccess)
        {
            await repository.SaveChangesAsync(cancellationToken);
        }

        return updated;
    }
}

/// <summary>Owner status changes. Publishing runs the fraud rules and notifies subscribers when a listing is flagged.</summary>
public sealed class ChangeListingStatusHandler(
    IListingRepository repository,
    IEnumerable<IListingEventsSubscriber> subscribers,
    TimeProvider clock)
{
    public async Task<Result<ListingStatus>> HandleAsync(Guid userId, Guid listingId, ListingAction action, CancellationToken cancellationToken)
    {
        var loaded = await OwnedListing.LoadAsync(repository, listingId, userId, cancellationToken);
        if (!loaded.IsSuccess)
        {
            return loaded.Error!;
        }

        var listing = loaded.Value!;
        var now = clock.GetUtcNow();
        var result = action switch
        {
            ListingAction.Publish => listing.Publish(
                FraudRules.Evaluate(listing.Details, await repository.GetFraudContextAsync(listing, cancellationToken)),
                now),
            ListingAction.Pause => listing.Pause(now),
            ListingAction.Resume => listing.Resume(now),
            ListingAction.Archive => listing.Archive(now),
            _ => AppError.Validation("Unknown action."),
        };
        if (!result.IsSuccess)
        {
            return result.Error!;
        }

        await repository.SaveChangesAsync(cancellationToken);

        if (action == ListingAction.Publish && listing.Status == ListingStatus.PendingReview)
        {
            var flagged = new ListingFlagged(listing.Id, listing.OwnerId, listing.Details.Title, listing.FraudFlags);
            foreach (var subscriber in subscribers)
            {
                await subscriber.OnListingFlaggedAsync(flagged, cancellationToken);
            }
        }

        return Result.Success(listing.Status);
    }
}
