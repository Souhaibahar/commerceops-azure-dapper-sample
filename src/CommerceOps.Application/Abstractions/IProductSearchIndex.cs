namespace CommerceOps.Application.Abstractions;

public interface IProductSearchIndex
{
    Task IndexProductAsync(ProductSearchDocument product, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProductSearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken);
}

public sealed record ProductSearchDocument(
    long ProductId,
    string Sku,
    string Name,
    string Brand,
    decimal CurrentPrice);

public sealed record ProductSearchResult(
    long ProductId,
    string Sku,
    string Name,
    string Brand,
    decimal CurrentPrice,
    double Score);
