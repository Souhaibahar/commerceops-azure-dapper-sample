namespace CommerceOps.Contracts.Responses;

public sealed record ProductDetails(
    long Id,
    string Sku,
    string Name,
    string Brand,
    string Description,
    string Status,
    decimal CurrentPrice,
    int AvailableQuantity,
    DateTimeOffset UpdatedAtUtc);
