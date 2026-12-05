namespace RentalPlatform.Listings.Domain;

/// <summary>A listing photo. The file itself lives in photo storage under <see cref="StorageKey"/>.</summary>
public sealed class Photo
{
    internal Photo(Guid id, Guid listingId, string storageKey, string contentType, long sizeBytes, string sha256, int sortOrder)
    {
        Id = id;
        ListingId = listingId;
        StorageKey = storageKey;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        Sha256 = sha256;
        SortOrder = sortOrder;
    }

    private Photo()
    {
    }

    public Guid Id { get; private set; }

    public Guid ListingId { get; private set; }

    public string StorageKey { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public long SizeBytes { get; private set; }

    /// <summary>Hex SHA-256 of the file, used to detect the same photo reused by different owners.</summary>
    public string Sha256 { get; private set; } = string.Empty;

    public int SortOrder { get; internal set; }
}
