using Microsoft.EntityFrameworkCore;
using ProductCatalog.Application.Products;
using ProductCatalog.Domain.Products;

namespace ProductCatalog.Infrastructure.Persistence;

internal sealed class ProductRepository(ProductCatalogDbContext context) : IProductRepository
{
    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken) =>
        await context.Products
            .AsNoTracking()
            .OrderBy(product => product.Id)
            .ToListAsync(cancellationToken);

    public Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        context.Products.FirstOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) =>
        context.Products.AnyAsync(product => product.Id == id, cancellationToken);

    public async Task AddAsync(Product product, CancellationToken cancellationToken)
    {
        context.Products.Add(product);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Product product, CancellationToken cancellationToken)
    {
        if (context.Entry(product).State == EntityState.Detached)
        {
            context.Products.Update(product);
        }

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // No row was affected: the product was deleted after it had been loaded.
            throw new ProductNotFoundException(product.Id);
        }
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var deletedRows = await context.Products
            .Where(product => product.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        return deletedRows > 0;
    }

    // Both stock operations are a single conditional UPDATE statement, so concurrent requests - including
    // requests served by different application instances - can neither lose an update nor oversell.
    public async Task<bool> TryIncreaseStockAsync(
        int id, int quantity, DateTimeOffset updatedAt, CancellationToken cancellationToken)
    {
        var updatedRows = await context.Products
            .Where(product => product.Id == id && product.StockAvailable <= int.MaxValue - quantity)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(product => product.StockAvailable, product => product.StockAvailable + quantity)
                    .SetProperty(product => product.UpdatedAt, updatedAt),
                cancellationToken);

        return updatedRows > 0;
    }

    public async Task<bool> TryDecreaseStockAsync(
        int id, int quantity, DateTimeOffset updatedAt, CancellationToken cancellationToken)
    {
        var updatedRows = await context.Products
            .Where(product => product.Id == id && product.StockAvailable >= quantity)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(product => product.StockAvailable, product => product.StockAvailable - quantity)
                    .SetProperty(product => product.UpdatedAt, updatedAt),
                cancellationToken);

        return updatedRows > 0;
    }
}
