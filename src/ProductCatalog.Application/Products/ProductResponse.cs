namespace ProductCatalog.Application.Products;

public sealed record ProductResponse(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int StockAvailable,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
