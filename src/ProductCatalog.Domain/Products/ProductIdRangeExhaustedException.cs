namespace ProductCatalog.Domain.Products;

public sealed class ProductIdRangeExhaustedException(Exception innerException)
    : Exception(
        $"No six-digit product ids are left: all ids between {Product.MinId} and {Product.MaxId} have been issued.",
        innerException);
