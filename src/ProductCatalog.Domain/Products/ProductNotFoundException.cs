namespace ProductCatalog.Domain.Products;

public sealed class ProductNotFoundException(int productId)
    : Exception($"Product with id {productId} was not found.")
{
    public int ProductId { get; } = productId;
}
