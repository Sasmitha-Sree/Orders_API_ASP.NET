using ProductCatalog.Domain.Products;

namespace ProductCatalog.UnitTests.Domain;

public sealed class ProductTests
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 1, 15, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidValues_SetsAllFields()
    {
        var product = Product.Create(123456, "  Keyboard  ", "  Mechanical  ", 49.99m, 10, CreatedAt);

        Assert.Equal(123456, product.Id);
        Assert.Equal("Keyboard", product.Name);
        Assert.Equal("Mechanical", product.Description);
        Assert.Equal(49.99m, product.Price);
        Assert.Equal(10, product.StockAvailable);
        Assert.Equal(CreatedAt, product.CreatedAt);
        Assert.Equal(CreatedAt, product.UpdatedAt);
    }

    [Theory]
    [InlineData(99_999)]
    [InlineData(1_000_000)]
    [InlineData(0)]
    [InlineData(-123456)]
    public void Create_WithIdThatIsNotSixDigits_Throws(int id)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Product.Create(id, "Keyboard", null, 1m, 0, CreatedAt));
    }

    [Theory]
    [InlineData(Product.MinId)]
    [InlineData(Product.MaxId)]
    public void Create_WithIdOnRangeBoundary_Succeeds(int id)
    {
        var product = Product.Create(id, "Keyboard", null, 1m, 0, CreatedAt);

        Assert.Equal(id, product.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => Product.Create(123456, name, null, 1m, 0, CreatedAt));
    }

    [Fact]
    public void Create_WithNegativePrice_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Product.Create(123456, "Keyboard", null, -0.01m, 0, CreatedAt));
    }

    [Fact]
    public void Create_WithNegativeStock_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Product.Create(123456, "Keyboard", null, 1m, -1, CreatedAt));
    }

    [Fact]
    public void Create_WithNameLongerThanMaximum_Throws()
    {
        var name = new string('x', Product.NameMaxLength + 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => Product.Create(123456, name, null, 1m, 0, CreatedAt));
    }

    [Fact]
    public void Create_RoundsPriceToTwoDecimalPlaces()
    {
        var product = Product.Create(123456, "Keyboard", null, 10.005m, 0, CreatedAt);

        Assert.Equal(10.01m, product.Price);
    }

    [Fact]
    public void Create_WithBlankDescription_StoresNoDescription()
    {
        var product = Product.Create(123456, "Keyboard", "   ", 1m, 0, CreatedAt);

        Assert.Null(product.Description);
    }

    [Fact]
    public void Update_ReplacesEditableFieldsAndKeepsIdentityAndCreationTime()
    {
        var product = Product.Create(123456, "Keyboard", "Mechanical", 49.99m, 10, CreatedAt);
        var updatedAt = CreatedAt.AddDays(1);

        product.Update("Mouse", null, 19.5m, 3, updatedAt);

        Assert.Equal(123456, product.Id);
        Assert.Equal("Mouse", product.Name);
        Assert.Null(product.Description);
        Assert.Equal(19.5m, product.Price);
        Assert.Equal(3, product.StockAvailable);
        Assert.Equal(CreatedAt, product.CreatedAt);
        Assert.Equal(updatedAt, product.UpdatedAt);
    }

    [Fact]
    public void Update_WithInvalidValues_LeavesProductUnchanged()
    {
        var product = Product.Create(123456, "Keyboard", "Mechanical", 49.99m, 10, CreatedAt);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => product.Update("Mouse", null, 19.5m, -1, CreatedAt.AddDays(1)));

        Assert.Equal("Keyboard", product.Name);
        Assert.Equal(10, product.StockAvailable);
        Assert.Equal(CreatedAt, product.UpdatedAt);
    }
}
