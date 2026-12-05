namespace RentalPlatform.SharedKernel;

/// <summary>One page of a query result.</summary>
public sealed record Page<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int TotalCount);
