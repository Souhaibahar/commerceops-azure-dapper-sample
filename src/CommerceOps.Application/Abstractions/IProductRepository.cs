using CommerceOps.Contracts.Responses;

namespace CommerceOps.Application.Abstractions;

public interface IProductRepository
{
    Task<IReadOnlyList<ProductListItem>> ListAsync(
        int pageSize,
        string? continuationToken,
        CancellationToken cancellationToken);

    Task<ProductDetails?> GetByIdAsync(long productId, CancellationToken cancellationToken);
}
