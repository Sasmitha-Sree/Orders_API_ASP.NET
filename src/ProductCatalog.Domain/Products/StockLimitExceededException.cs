namespace ProductCatalog.Domain.Products;

public sealed class StockLimitExceededException(int productId, int requestedQuantity)
    : Exception($"Adding {requestedQuantity} unit(s) to product {productId} would exceed the maximum stock of {int.MaxValue}.")
{
    public int ProductId { get; } = productId;

    public int RequestedQuantity { get; } = requestedQuantity;
}
