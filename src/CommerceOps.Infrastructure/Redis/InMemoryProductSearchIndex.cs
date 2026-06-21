using System.Collections.Concurrent;
using CommerceOps.Application.Abstractions;

namespace CommerceOps.Infrastructure.Redis;

public sealed class InMemoryProductSearchIndex : IProductSearchIndex
{
    private readonly ConcurrentDictionary<long, ProductSearchDocument> _documents = new();

    public Task IndexProductAsync(ProductSearchDocument product, CancellationToken cancellationToken)
    {
        _documents[product.ProductId] = product;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ProductSearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken)
    {
        var normalized = query.Trim();
        if (normalized.Length == 0)
        {
            return Task.FromResult<IReadOnlyList<ProductSearchResult>>([]);
        }

        var results = _documents.Values
            .Where(product =>
                product.Sku.Contains(normalized, StringComparison.OrdinalIgnoreCase)
                || product.Name.Contains(normalized, StringComparison.OrdinalIgnoreCase)
                || product.Brand.Contains(normalized, StringComparison.OrdinalIgnoreCase))
            .Select(product => new ProductSearchResult(
                product.ProductId,
                product.Sku,
                product.Name,
                product.Brand,
                product.CurrentPrice,
                Score: product.Sku.Equals(normalized, StringComparison.OrdinalIgnoreCase) ? 1.0 : 0.5))
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.Sku, StringComparer.Ordinal)
            .ToArray();

        return Task.FromResult<IReadOnlyList<ProductSearchResult>>(results);
    }
}
