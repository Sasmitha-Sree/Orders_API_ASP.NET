using Microsoft.Extensions.Logging;
using ProductCatalog.Domain.Products;

namespace ProductCatalog.Application.Products;

public sealed class ProductService(
    IProductRepository repository,
    IProductIdGenerator idGenerator,
    TimeProvider timeProvider,
    ILogger<ProductService> logger) : IProductService
{
    public async Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var id = await idGenerator.NextIdAsync(cancellationToken);

        // Price and stock are nullable only so that a missing value is reported instead of defaulting to zero;
        // request validation guarantees they are present here.
        var product = Product.Create(
            id,
            request.Name,
            request.Description,
            request.Price!.Value,
            request.StockAvailable!.Value,
            timeProvider.GetUtcNow());

        await repository.AddAsync(product, cancellationToken);
        logger.LogInformation("Created product {ProductId}.", product.Id);

        return product.ToResponse();
    }

    public async Task<IReadOnlyList<ProductResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var products = await repository.GetAllAsync(cancellationToken);
        return products.Select(product => product.ToResponse()).ToList();
    }

    public async Task<ProductResponse> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var product = await GetRequiredProductAsync(id, cancellationToken);
        return product.ToResponse();
    }

    public async Task<ProductResponse> UpdateAsync(
        int id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var product = await GetRequiredProductAsync(id, cancellationToken);
        product.Update(
            request.Name,
            request.Description,
            request.Price!.Value,
            request.StockAvailable!.Value,
            timeProvider.GetUtcNow());

        await repository.UpdateAsync(product, cancellationToken);
        logger.LogInformation("Updated product {ProductId}.", id);

        return product.ToResponse();
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        if (!await repository.DeleteAsync(id, cancellationToken))
        {
            throw new ProductNotFoundException(id);
        }

        logger.LogInformation("Deleted product {ProductId}.", id);
    }

    public async Task<ProductResponse> AddStockAsync(int id, int quantity, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        var updated = await repository.TryIncreaseStockAsync(
            id, quantity, timeProvider.GetUtcNow(), cancellationToken);
        if (!updated)
        {
            await EnsureProductExistsAsync(id, cancellationToken);
            throw new StockLimitExceededException(id, quantity);
        }

        logger.LogInformation("Added {Quantity} unit(s) to the stock of product {ProductId}.", quantity, id);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<ProductResponse> DecrementStockAsync(int id, int quantity, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        var updated = await repository.TryDecreaseStockAsync(
            id, quantity, timeProvider.GetUtcNow(), cancellationToken);
        if (!updated)
        {
            await EnsureProductExistsAsync(id, cancellationToken);
            throw new InsufficientStockException(id, quantity);
        }

        logger.LogInformation("Removed {Quantity} unit(s) from the stock of product {ProductId}.", quantity, id);
        return await GetByIdAsync(id, cancellationToken);
    }

    private async Task<Product> GetRequiredProductAsync(int id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, cancellationToken) ?? throw new ProductNotFoundException(id);

    private async Task EnsureProductExistsAsync(int id, CancellationToken cancellationToken)
    {
        if (!await repository.ExistsAsync(id, cancellationToken))
        {
            throw new ProductNotFoundException(id);
        }
    }
}
