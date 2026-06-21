using CommerceOps.Application.Abstractions;
using CommerceOps.Contracts.Responses;

namespace CommerceOps.Application.Products;

public sealed class ProductCatalogService(IProductRepository products)
{
    public Task<IReadOnlyList<ProductListItem>> ListAsync(
        int pageSize,
        string? continuationToken,
        CancellationToken cancellationToken)
    {
        var boundedPageSize = Math.Clamp(pageSize, 1, 100);
        return products.ListAsync(boundedPageSize, continuationToken, cancellationToken);
    }

    public Task<ProductDetails?> GetByIdAsync(long productId, CancellationToken cancellationToken)
    {
        if (productId <= 0)
        {
            throw new ArgumentException("Product id must be greater than zero.", nameof(productId));
        }

        return products.GetByIdAsync(productId, cancellationToken);
    }
}
