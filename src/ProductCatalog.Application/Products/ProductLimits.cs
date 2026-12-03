namespace ProductCatalog.Application.Products;

internal static class ProductLimits
{
    // Strings because RangeAttribute only accepts decimal bounds in that form.
    public const string MinPrice = "0";
    public const string MaxPrice = "999999999.99";
}
