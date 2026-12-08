using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Application;

/// <summary>Who is looking at a listing; decides visibility of listings that are not public.</summary>
public sealed record Viewer(Guid? UserId, bool IsModerator)
{
    public static readonly Viewer Anonymous = new(null, false);

    /// <summary>A deleted listing is gone for its owner too; only moderators can still open (and restore) it.</summary>
    public bool CanSee(Listing listing) =>
        IsModerator || listing.IsPublic || (listing.DeletedAt is null && UserId is { } id && listing.IsOwnedBy(id));
}
