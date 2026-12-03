using ProductCatalog.Domain.Products;

namespace ProductCatalog.Application.Products;

internal static class ProductMappings
{
    public static ProductResponse ToResponse(this Product product) =>
        new(
            product.Id,
            product.Name,
            product.Description,
            product.Price,
            product.StockAvailable,
            product.CreatedAt,
            product.UpdatedAt);
}
