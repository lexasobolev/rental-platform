namespace RentalPlatform.Listings.Domain;

/// <summary>A listing saved by a user for later.</summary>
public sealed class Favorite
{
    public Favorite(Guid userId, Guid listingId, DateTimeOffset createdAt)
    {
        UserId = userId;
        ListingId = listingId;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }

    public Guid ListingId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
