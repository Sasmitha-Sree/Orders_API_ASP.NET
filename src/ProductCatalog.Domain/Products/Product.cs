namespace ProductCatalog.Domain.Products;

/// <summary>
/// A product that can be stocked and sold. Its <see cref="Id"/> is the unique six-digit product number.
/// </summary>
public sealed class Product
{
    public const int MinId = 100_000;
    public const int MaxId = 999_999;
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 1000;
    public const int PriceDecimalPlaces = 2;

    // Required by EF Core to materialize entities.
    private Product()
    {
    }

    public int Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public decimal Price { get; private set; }

    public int StockAvailable { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Product Create(
        int id,
        string name,
        string? description,
        decimal price,
        int stockAvailable,
        DateTimeOffset createdAt)
    {
        if (id is < MinId or > MaxId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(id), id, $"Product id must be a six-digit number between {MinId} and {MaxId}.");
        }

        var product = new Product { Id = id, CreatedAt = createdAt };
        product.Update(name, description, price, stockAvailable, createdAt);
        return product;
    }

    public void Update(string name, string? description, decimal price, int stockAvailable, DateTimeOffset updatedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(price);
        ArgumentOutOfRangeException.ThrowIfNegative(stockAvailable);

        var trimmedName = name.Trim();
        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedName.Length, NameMaxLength, nameof(name));
        if (trimmedDescription is not null)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(
                trimmedDescription.Length, DescriptionMaxLength, nameof(description));
        }

        Name = trimmedName;
        Description = trimmedDescription;
        Price = decimal.Round(price, PriceDecimalPlaces, MidpointRounding.AwayFromZero);
        StockAvailable = stockAvailable;
        UpdatedAt = updatedAt;
    }
}
