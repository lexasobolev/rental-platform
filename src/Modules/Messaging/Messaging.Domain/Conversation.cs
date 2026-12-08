using RentalPlatform.SharedKernel;

namespace RentalPlatform.Messaging.Domain;

/// <summary>A private thread between a prospective tenant and the owner of one listing.</summary>
public sealed class Conversation
{
    private Conversation()
    {
    }

    public Guid Id { get; private set; }

    public Guid ListingId { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid OwnerId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset LastMessageAt { get; private set; }

    public static Result<Conversation> Start(Guid listingId, Guid tenantId, Guid ownerId, DateTimeOffset now)
    {
        if (tenantId == ownerId)
        {
            return AppError.Validation("You cannot start a conversation about your own listing.");
        }

        return Result.Success(new Conversation
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            TenantId = tenantId,
            OwnerId = ownerId,
            CreatedAt = now,
            LastMessageAt = now,
        });
    }

    public bool IsParticipant(Guid userId) => userId == TenantId || userId == OwnerId;

    public Guid OtherParticipant(Guid userId) => userId == TenantId ? OwnerId : TenantId;

    /// <summary>Creates a message; the text must already have passed <see cref="SpamRules"/>.</summary>
    public Result<Message> Post(Guid senderId, string text, DateTimeOffset now)
    {
        if (!IsParticipant(senderId))
        {
            return AppError.NotFound("Conversation not found.");
        }

        var clean = MessageText.Normalize(text);
        if (!clean.IsSuccess)
        {
            return clean.Error!;
        }

        LastMessageAt = now;
        return Result.Success(new Message(Guid.NewGuid(), Id, senderId, clean.Value!, now));
    }

    /// <summary>A photo with an optional caption; <paramref name="extension"/> comes from <c>PhotoFormat.Detect</c>.</summary>
    public Result<Message> PostPhoto(Guid senderId, string extension, string? caption, DateTimeOffset now)
    {
        if (!IsParticipant(senderId))
        {
            return AppError.NotFound("Conversation not found.");
        }

        var clean = MessageText.NormalizeCaption(caption);
        if (!clean.IsSuccess)
        {
            return clean.Error!;
        }

        LastMessageAt = now;
        var key = $"{Id:N}/{Guid.NewGuid():N}{extension}";
        return Result.Success(new Message(Guid.NewGuid(), Id, senderId, clean.Value!, now, key));
    }
}
