namespace RentalPlatform.Moderation.Contracts;

/// <summary>Public facts about moderation for other modules.</summary>
public interface IModerationModule
{
    Task<int> OpenReportCountAsync(Guid listingId, CancellationToken cancellationToken);
}
