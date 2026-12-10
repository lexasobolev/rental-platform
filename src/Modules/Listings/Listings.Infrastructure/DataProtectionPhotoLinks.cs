using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using RentalPlatform.Listings.Application;

namespace RentalPlatform.Listings.Infrastructure;

/// <summary>
/// Signs photo paths with ASP.NET Core Data Protection. Tokens expire after <see cref="Lifetime"/>; with several API
/// instances the key ring must be shared (persisted to the database or a shared folder) for tokens to verify everywhere.
/// </summary>
public sealed class DataProtectionPhotoLinks(IDataProtectionProvider provider) : IPhotoLinks
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(12);

    private readonly ITimeLimitedDataProtector protector =
        provider.CreateProtector("RentalPlatform.Listings.PhotoLinks").ToTimeLimitedDataProtector();

    public string Sign(string path) => protector.Protect(path, Lifetime);

    public bool IsValid(string path, string? token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return false;
        }

        try
        {
            return string.Equals(protector.Unprotect(token), path, StringComparison.Ordinal);
        }
        catch (CryptographicException)
        {
            // Tampered, expired or signed with another key ring.
            return false;
        }
    }
}
