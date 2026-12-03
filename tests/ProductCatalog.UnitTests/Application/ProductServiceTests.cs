using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using ProductCatalog.Application.Products;
using ProductCatalog.Domain.Products;

namespace ProductCatalog.UnitTests.Application;

public sealed class ProductServiceTests
{
    private const int ProductId = 123456;
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 9, 0, 0, TimeSpan.Zero);

    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();
    private readonly IProductIdGenerator _idGenerator = Substitute.For<IProductIdGenerator>();
    private readonly ProductService _service;

    public ProductServiceTests()
    {
        _service = new ProductService(
            _repository, _idGenerator, new FixedTimeProvider(Now), NullLogger<ProductService>.Instance);
    }

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateAsync_PersistsProductWithGeneratedId()
    {
        _idGenerator.NextIdAsync(CancellationToken).Returns(ProductId);
        var request = new CreateProductRequest
        {
            Name = "Keyboard",
            Description = "Mechanical",
            Price = 49.99m,
            StockAvailable = 10,
        };

        var response = await _service.CreateAsync(request, CancellationToken);

        Assert.Equal(new ProductResponse(ProductId, "Keyboard", "Mechanical", 49.99m, 10, Now, Now), response);
        await _repository.Received(1).AddAsync(
            Arg.Is<Product>(product => product.Id == ProductId && product.StockAvailable == 10),
            CancellationToken);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsEveryProductWithItsStock()
    {
        _repository.GetAllAsync(CancellationToken).Returns(
        [
            CreateProduct(100000, stockAvailable: 5),
            CreateProduct(100001, stockAvailable: 0),
        ]);

        var responses = await _service.GetAllAsync(CancellationToken);

        Assert.Equal([100000, 100001], responses.Select(response => response.Id));
        Assert.Equal([5, 0], responses.Select(response => response.StockAvailable));
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductDoesNotExist_ThrowsProductNotFound()
    {
        var exception = await Assert.ThrowsAsync<ProductNotFoundException>(
            () => _service.GetByIdAsync(ProductId, CancellationToken));

        Assert.Equal(ProductId, exception.ProductId);
    }

    [Fact]
    public async Task UpdateAsync_ReplacesFieldsAndPersists()
    {
        var product = CreateProduct(ProductId, stockAvailable: 10, createdAt: Now.AddDays(-1));
        _repository.GetByIdAsync(ProductId, CancellationToken).Returns(product);
        var request = new UpdateProductRequest { Name = "Mouse", Price = 19.5m, StockAvailable = 3 };

        var response = await _service.UpdateAsync(ProductId, request, CancellationToken);

        Assert.Equal(new ProductResponse(ProductId, "Mouse", null, 19.5m, 3, Now.AddDays(-1), Now), response);
        await _repository.Received(1).UpdateAsync(product, CancellationToken);
    }

    [Fact]
    public async Task UpdateAsync_WhenProductDoesNotExist_ThrowsProductNotFoundWithoutPersisting()
    {
        var request = new UpdateProductRequest { Name = "Mouse", Price = 19.5m, StockAvailable = 3 };

        await Assert.ThrowsAsync<ProductNotFoundException>(
            () => _service.UpdateAsync(ProductId, request, CancellationToken));

        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, CancellationToken);
    }

    [Fact]
    public async Task DeleteAsync_WhenProductDoesNotExist_ThrowsProductNotFound()
    {
        _repository.DeleteAsync(ProductId, CancellationToken).Returns(false);

        await Assert.ThrowsAsync<ProductNotFoundException>(() => _service.DeleteAsync(ProductId, CancellationToken));
    }

    [Fact]
    public async Task DeleteAsync_WhenProductExists_Completes()
    {
        _repository.DeleteAsync(ProductId, CancellationToken).Returns(true);

        await _service.DeleteAsync(ProductId, CancellationToken);

        await _repository.Received(1).DeleteAsync(ProductId, CancellationToken);
    }

    [Fact]
    public async Task DecrementStockAsync_WhenStockIsSufficient_ReturnsUpdatedProduct()
    {
        _repository.TryDecreaseStockAsync(ProductId, 4, Now, CancellationToken).Returns(true);
        _repository.GetByIdAsync(ProductId, CancellationToken).Returns(CreateProduct(ProductId, stockAvailable: 6));

        var response = await _service.DecrementStockAsync(ProductId, 4, CancellationToken);

        Assert.Equal(6, response.StockAvailable);
    }

    [Fact]
    public async Task DecrementStockAsync_WhenStockIsInsufficient_ThrowsInsufficientStock()
    {
        _repository.TryDecreaseStockAsync(ProductId, 4, Now, CancellationToken).Returns(false);
        _repository.ExistsAsync(ProductId, CancellationToken).Returns(true);

        var exception = await Assert.ThrowsAsync<InsufficientStockException>(
            () => _service.DecrementStockAsync(ProductId, 4, CancellationToken));

        Assert.Equal(ProductId, exception.ProductId);
        Assert.Equal(4, exception.RequestedQuantity);
    }

    [Fact]
    public async Task DecrementStockAsync_WhenProductDoesNotExist_ThrowsProductNotFound()
    {
        _repository.TryDecreaseStockAsync(ProductId, 4, Now, CancellationToken).Returns(false);
        _repository.ExistsAsync(ProductId, CancellationToken).Returns(false);

        await Assert.ThrowsAsync<ProductNotFoundException>(
            () => _service.DecrementStockAsync(ProductId, 4, CancellationToken));
    }

    [Fact]
    public async Task AddStockAsync_WhenProductExists_ReturnsUpdatedProduct()
    {
        _repository.TryIncreaseStockAsync(ProductId, 4, Now, CancellationToken).Returns(true);
        _repository.GetByIdAsync(ProductId, CancellationToken).Returns(CreateProduct(ProductId, stockAvailable: 14));

        var response = await _service.AddStockAsync(ProductId, 4, CancellationToken);

        Assert.Equal(14, response.StockAvailable);
    }

    [Fact]
    public async Task AddStockAsync_WhenProductDoesNotExist_ThrowsProductNotFound()
    {
        _repository.TryIncreaseStockAsync(ProductId, 4, Now, CancellationToken).Returns(false);
        _repository.ExistsAsync(ProductId, CancellationToken).Returns(false);

        await Assert.ThrowsAsync<ProductNotFoundException>(
            () => _service.AddStockAsync(ProductId, 4, CancellationToken));
    }

    [Fact]
    public async Task AddStockAsync_WhenStockWouldExceedMaximum_ThrowsStockLimitExceeded()
    {
        _repository.TryIncreaseStockAsync(ProductId, 4, Now, CancellationToken).Returns(false);
        _repository.ExistsAsync(ProductId, CancellationToken).Returns(true);

        await Assert.ThrowsAsync<StockLimitExceededException>(
            () => _service.AddStockAsync(ProductId, 4, CancellationToken));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task StockOperations_WithNonPositiveQuantity_ThrowWithoutTouchingTheRepository(int quantity)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _service.AddStockAsync(ProductId, quantity, CancellationToken));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _service.DecrementStockAsync(ProductId, quantity, CancellationToken));

        Assert.Empty(_repository.ReceivedCalls());
    }

    private static Product CreateProduct(int id, int stockAvailable, DateTimeOffset? createdAt = null) =>
        Product.Create(id, "Keyboard", "Mechanical", 49.99m, stockAvailable, createdAt ?? Now);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
