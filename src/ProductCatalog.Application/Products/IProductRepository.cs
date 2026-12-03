using ProductCatalog.Domain.Products;

namespace ProductCatalog.Application.Products;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken);

    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);

    Task AddAsync(Product product, CancellationToken cancellationToken);

    /// <exception cref="ProductNotFoundException">The product no longer exists.</exception>
    Task UpdateAsync(Product product, CancellationToken cancellationToken);

    /// <returns><c>false</c> when no product has the given id.</returns>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// Atomically adds <paramref name="quantity"/> to the stock of a product.
    /// </summary>
    /// <returns><c>false</c> when the product does not exist or the stock would exceed its maximum.</returns>
    Task<bool> TryIncreaseStockAsync(
        int id, int quantity, DateTimeOffset updatedAt, CancellationToken cancellationToken);

    /// <summary>
    /// Atomically removes <paramref name="quantity"/> from the stock of a product, never letting it go negative.
    /// </summary>
    /// <returns><c>false</c> when the product does not exist or has less stock than requested.</returns>
    Task<bool> TryDecreaseStockAsync(
        int id, int quantity, DateTimeOffset updatedAt, CancellationToken cancellationToken);
}
