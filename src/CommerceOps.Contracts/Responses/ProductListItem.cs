namespace CommerceOps.Contracts.Responses;

public sealed record ProductListItem(
    long Id,
    string Sku,
    string Name,
    string Brand,
    string Status,
    decimal CurrentPrice,
    int AvailableQuantity,
    DateTimeOffset UpdatedAtUtc);
