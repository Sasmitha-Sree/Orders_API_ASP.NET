namespace ProductCatalog.Domain.Products;

public sealed class InsufficientStockException(int productId, int requestedQuantity)
    : Exception($"Product {productId} does not have enough stock to remove {requestedQuantity} unit(s).")
{
    public int ProductId { get; } = productId;

    public int RequestedQuantity { get; } = requestedQuantity;
}
