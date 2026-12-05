using RentalPlatform.SharedKernel;

namespace RentalPlatform.Listings.Domain;

public enum ListingStatus
{
    Draft,
    PendingReview,
    Active,
    Paused,
    Archived,
}

/// <summary>A rental offer published by an owner. Prices are monthly, in Thai baht.</summary>
public sealed class Listing
{
    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public decimal PriceMonthThb { get; private set; }
    public decimal DepositThb { get; private set; }
    public int MinStayMonths { get; private set; }
    public ListingStatus Status { get; private set; }

    private Listing()
    {
    }

    public static Result<Listing> CreateDraft(Guid ownerId, string title, decimal priceMonthThb, decimal depositThb, int minStayMonths)
    {
        if (ownerId == Guid.Empty)
        {
            return Result.Failure<Listing>(AppError.Validation("Owner is required."));
        }

        if (string.IsNullOrWhiteSpace(title) || title.Length > 120)
        {
            return Result.Failure<Listing>(AppError.Validation("Title must be 1–120 characters."));
        }

        if (priceMonthThb <= 0)
        {
            return Result.Failure<Listing>(AppError.Validation("Monthly price must be positive."));
        }

        if (depositThb < 0)
        {
            return Result.Failure<Listing>(AppError.Validation("Deposit cannot be negative."));
        }

        if (minStayMonths is < 1 or > 24)
        {
            return Result.Failure<Listing>(AppError.Validation("Minimum stay must be 1–24 months."));
        }

        return Result.Success(new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            Title = title.Trim(),
            PriceMonthThb = priceMonthThb,
            DepositThb = depositThb,
            MinStayMonths = minStayMonths,
            Status = ListingStatus.Draft,
        });
    }
}
