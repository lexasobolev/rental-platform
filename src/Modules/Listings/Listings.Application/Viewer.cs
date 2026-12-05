using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Application;

/// <summary>Who is looking at a listing; decides visibility of non-active listings.</summary>
public sealed record Viewer(Guid? UserId, bool IsModerator)
{
    public static readonly Viewer Anonymous = new(null, false);

    public bool CanSee(Listing listing) =>
        listing.Status == ListingStatus.Active || IsModerator || (UserId is { } id && listing.IsOwnedBy(id));
}
