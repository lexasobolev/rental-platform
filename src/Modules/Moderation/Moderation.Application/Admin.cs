using RentalPlatform.Identity.Contracts;
using RentalPlatform.Listings.Contracts;
using RentalPlatform.Moderation.Domain;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Moderation.Application;

public interface IAdminLog
{
    void Add(AdminAction action);

    Task<IReadOnlyList<AdminAction>> RecentAsync(int take, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed record ReasonRequest(string? Reason);

public sealed record AdminActionDto(
    Guid Id, Guid ActorId, string ActorName, AdminActionKind Kind, Guid TargetId, string Subject, string? Reason, DateTimeOffset At);

public sealed class SearchAccountsHandler(IUserAdministration accounts)
{
    public const int MaxItems = 100;

    public Task<IReadOnlyList<AccountView>> HandleAsync(string? query, CancellationToken ct) => accounts.SearchAsync(query, MaxItems, ct);
}

public sealed class BanUserHandler(IUserAdministration accounts, IListingsModule listings, IAdminLog log, TimeProvider clock)
{
    /// <summary>Blocks the account and takes all its listings out of search. Moderators cannot be banned (nor ban themselves).</summary>
    public async Task<Result<AccountView>> HandleAsync(Guid moderatorId, Guid userId, string? reason, CancellationToken ct)
    {
        var clean = AdminAction.RequireReason(reason);
        if (!clean.IsSuccess)
        {
            return clean.Error!;
        }

        var account = await accounts.GetAsync(userId, ct);
        if (account is null)
        {
            return AppError.NotFound("User not found.");
        }

        if (account.IsModerator || userId == moderatorId)
        {
            return AppError.Validation("Moderators cannot be banned here.");
        }

        if (account.BannedAt is not null)
        {
            return AppError.Conflict("The user is already banned.");
        }

        var now = clock.GetUtcNow();
        await accounts.BanAsync(userId, clean.Value!, now, ct);
        await listings.SetOwnerSuspendedAsync(userId, suspended: true, ct);
        log.Add(AdminAction.Record(moderatorId, AdminActionKind.BanUser, userId, account.Email, clean.Value, now));
        await log.SaveChangesAsync(ct);
        return Result.Success((await accounts.GetAsync(userId, ct))!);
    }
}

public sealed class UnbanUserHandler(IUserAdministration accounts, IListingsModule listings, IAdminLog log, TimeProvider clock)
{
    /// <summary>Lets the user sign in again and puts their listings back as they were.</summary>
    public async Task<Result<AccountView>> HandleAsync(Guid moderatorId, Guid userId, CancellationToken ct)
    {
        var account = await accounts.GetAsync(userId, ct);
        if (account is null)
        {
            return AppError.NotFound("User not found.");
        }

        if (account.BannedAt is null)
        {
            return AppError.Conflict("The user is not banned.");
        }

        await accounts.UnbanAsync(userId, ct);
        await listings.SetOwnerSuspendedAsync(userId, suspended: false, ct);
        log.Add(AdminAction.Record(moderatorId, AdminActionKind.UnbanUser, userId, account.Email, null, clock.GetUtcNow()));
        await log.SaveChangesAsync(ct);
        return Result.Success((await accounts.GetAsync(userId, ct))!);
    }
}

public sealed class DeleteListingHandler(IListingsModule listings, IAdminLog log, TimeProvider clock)
{
    /// <summary>Soft delete: the listing disappears for everyone but moderators and can be restored.</summary>
    public async Task<Result<Unit>> HandleAsync(Guid moderatorId, Guid listingId, string? reason, CancellationToken ct)
    {
        var clean = AdminAction.RequireReason(reason);
        if (!clean.IsSuccess)
        {
            return clean.Error!;
        }

        var listing = await listings.GetSummaryAsync(listingId, ct);
        if (listing is null)
        {
            return AppError.NotFound("Listing not found.");
        }

        if (!await listings.DeleteAsync(listingId, clean.Value!, ct))
        {
            return AppError.Conflict("The listing is already deleted.");
        }

        log.Add(AdminAction.Record(moderatorId, AdminActionKind.DeleteListing, listingId, listing.Title, clean.Value, clock.GetUtcNow()));
        await log.SaveChangesAsync(ct);
        return Result.Ok();
    }
}

public sealed class RestoreListingHandler(IListingsModule listings, IAdminLog log, TimeProvider clock)
{
    public async Task<Result<Unit>> HandleAsync(Guid moderatorId, Guid listingId, CancellationToken ct)
    {
        var listing = await listings.GetSummaryAsync(listingId, ct);
        if (listing is null)
        {
            return AppError.NotFound("Listing not found.");
        }

        if (!await listings.RestoreAsync(listingId, ct))
        {
            return AppError.Conflict("The listing is not deleted.");
        }

        log.Add(AdminAction.Record(moderatorId, AdminActionKind.RestoreListing, listingId, listing.Title, null, clock.GetUtcNow()));
        await log.SaveChangesAsync(ct);
        return Result.Ok();
    }
}

public sealed class AdminLogHandler(IAdminLog log, IUserDirectory users)
{
    public const int MaxItems = 200;

    public async Task<IReadOnlyList<AdminActionDto>> HandleAsync(CancellationToken ct)
    {
        var actions = await log.RecentAsync(MaxItems, ct);
        var names = await users.GetDisplayNamesAsync(actions.Select(a => a.ActorId).Distinct().ToList(), ct);
        return actions
            .Select(a => new AdminActionDto(a.Id, a.ActorId, names.GetValueOrDefault(a.ActorId, "Moderator"), a.Kind, a.TargetId, a.Subject, a.Reason, a.At))
            .ToList();
    }
}
