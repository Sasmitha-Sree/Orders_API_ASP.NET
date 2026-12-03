using ProductCatalog.Domain.Products;

namespace ProductCatalog.Application.Products;

public interface IProductService
{
    Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProductResponse>> GetAllAsync(CancellationToken cancellationToken);

    /// <exception cref="ProductNotFoundException">No product has the given id.</exception>
    Task<ProductResponse> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <exception cref="ProductNotFoundException">No product has the given id.</exception>
    Task<ProductResponse> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken);

    /// <exception cref="ProductNotFoundException">No product has the given id.</exception>
    Task DeleteAsync(int id, CancellationToken cancellationToken);

    /// <exception cref="ProductNotFoundException">No product has the given id.</exception>
    /// <exception cref="StockLimitExceededException">The stock would exceed its maximum.</exception>
    Task<ProductResponse> AddStockAsync(int id, int quantity, CancellationToken cancellationToken);

    /// <exception cref="ProductNotFoundException">No product has the given id.</exception>
    /// <exception cref="InsufficientStockException">The product has less stock than requested.</exception>
    Task<ProductResponse> DecrementStockAsync(int id, int quantity, CancellationToken cancellationToken);
}
