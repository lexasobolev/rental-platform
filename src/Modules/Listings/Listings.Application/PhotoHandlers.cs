using System.Security.Cryptography;
using RentalPlatform.Listings.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Listings.Application;

public sealed record PhotoDto(Guid Id, string Url, int SortOrder);

/// <summary>A photo to stream; <see cref="IsPublic"/> says whether shared caches may keep it.</summary>
public sealed record PhotoFile(Stream Content, string ContentType, bool IsPublic);

public sealed class UploadPhotoHandler(IListingRepository repository, IPhotoStorage storage, IPhotoLinks links, TimeProvider clock)
{
    /// <summary>Validates size and file signature, stores the file under a server-generated key and attaches it.</summary>
    public async Task<Result<PhotoDto>> HandleAsync(Guid userId, Guid listingId, Stream content, long length, CancellationToken cancellationToken)
    {
        if (length is <= 0 or > PhotoFormat.MaxBytes)
        {
            return AppError.Validation($"A photo must be at most {PhotoFormat.MaxBytes / 1024 / 1024} MB.");
        }

        var loaded = await OwnedListing.LoadAsync(repository, listingId, userId, cancellationToken);
        if (!loaded.IsSuccess)
        {
            return loaded.Error!;
        }

        // Buffer the upload (≤ 10 MB) to inspect the signature and hash it before anything is stored.
        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length > PhotoFormat.MaxBytes)
        {
            return AppError.Validation($"A photo must be at most {PhotoFormat.MaxBytes / 1024 / 1024} MB.");
        }

        var format = PhotoFormat.Detect(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, PhotoFormat.HeaderLength)));
        if (format is null)
        {
            return AppError.Validation("Only JPEG, PNG and WebP photos are accepted.");
        }

        var sha256 = Convert.ToHexStringLower(SHA256.HashData(buffer.GetBuffer().AsSpan(0, (int)buffer.Length)));
        var key = $"{listingId:N}/{Guid.NewGuid():N}{format.Value.Extension}";

        var listing = loaded.Value!;
        var photo = listing.AddPhoto(key, format.Value.ContentType, buffer.Length, sha256, clock.GetUtcNow());
        if (!photo.IsSuccess)
        {
            return photo.Error!;
        }

        buffer.Position = 0;
        await storage.SaveAsync(key, buffer, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(listingId, photo.Value!, links));
    }

    /// <summary>With <paramref name="links"/> the URL carries a signed token, for listings visitors cannot see.</summary>
    internal static PhotoDto ToDto(Guid listingId, Photo photo, IPhotoLinks? links)
    {
        var url = PhotoUrls.For(listingId, photo.Id);
        return new(photo.Id, links is null ? url : PhotoUrls.WithToken(url, links), photo.SortOrder);
    }
}

public sealed class DeletePhotoHandler(IListingRepository repository, IPhotoStorage storage, TimeProvider clock)
{
    public async Task<Result<Unit>> HandleAsync(Guid userId, Guid listingId, Guid photoId, CancellationToken cancellationToken)
    {
        var loaded = await OwnedListing.LoadAsync(repository, listingId, userId, cancellationToken);
        if (!loaded.IsSuccess)
        {
            return loaded.Error!;
        }

        var removed = loaded.Value!.RemovePhoto(photoId, clock.GetUtcNow());
        if (!removed.IsSuccess)
        {
            return removed.Error!;
        }

        await repository.SaveChangesAsync(cancellationToken);
        await storage.DeleteAsync(removed.Value!.StorageKey, cancellationToken);
        return Result.Ok();
    }
}

public sealed class ReorderPhotosHandler(IListingRepository repository, IPhotoLinks links, TimeProvider clock)
{
    public async Task<Result<IReadOnlyList<PhotoDto>>> HandleAsync(
        Guid userId,
        Guid listingId,
        IReadOnlyList<Guid> photoIds,
        CancellationToken cancellationToken)
    {
        var loaded = await OwnedListing.LoadAsync(repository, listingId, userId, cancellationToken);
        if (!loaded.IsSuccess)
        {
            return loaded.Error!;
        }

        var listing = loaded.Value!;
        var reordered = listing.ReorderPhotos(photoIds, clock.GetUtcNow());
        if (!reordered.IsSuccess)
        {
            return reordered.Error!;
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success<IReadOnlyList<PhotoDto>>(listing.Photos.Select(p => UploadPhotoHandler.ToDto(listingId, p, listing.IsPublic ? null : links)).ToList());
    }
}

/// <summary>
/// Streams a photo. Image requests from browsers carry no bearer token: photos of public listings are open to all;
/// photos of any other listing (draft, hidden, deleted, owner banned) need the short-lived signed token that only
/// the owner's and moderators' views hand out, so hiding a listing also takes its photos offline.
/// </summary>
public sealed class GetPhotoHandler(IListingRepository repository, IPhotoStorage storage, IPhotoLinks links)
{
    public async Task<Result<PhotoFile>> HandleAsync(Guid listingId, Guid photoId, string? token, CancellationToken cancellationToken)
    {
        var listing = await repository.GetAsync(listingId, cancellationToken);
        var photo = listing?.Photos.FirstOrDefault(p => p.Id == photoId);
        if (photo is null || (!listing!.IsPublic && !links.IsValid(PhotoUrls.For(listingId, photoId), token)))
        {
            return AppError.NotFound("Photo not found.");
        }

        var stream = await storage.OpenReadAsync(photo.StorageKey, cancellationToken);
        return stream is null ? AppError.NotFound("Photo not found.") : Result.Success(new PhotoFile(stream, photo.ContentType, listing.IsPublic));
    }
}

/// <summary>Time-limited signatures for photo URLs of listings that are not public (see <see cref="GetPhotoHandler"/>).</summary>
public interface IPhotoLinks
{
    string Sign(string path);

    bool IsValid(string path, string? token);
}

public static class PhotoUrls
{
    public static string For(Guid listingId, Guid photoId) => $"/api/listings/{listingId}/photos/{photoId}";

    public static string WithToken(string url, IPhotoLinks links) => $"{url}?t={Uri.EscapeDataString(links.Sign(url))}";
}
