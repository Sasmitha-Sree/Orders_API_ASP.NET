using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ProductCatalog.Application.Products;
using ProductCatalog.Domain.Products;

namespace ProductCatalog.UnitTests.Api;

public sealed class ProductsEndpointsTests : IDisposable
{
    private const int ProductId = 123456;

    private static readonly ProductResponse Keyboard = new(
        ProductId,
        "Keyboard",
        "Mechanical",
        49.99m,
        10,
        new DateTimeOffset(2026, 1, 15, 9, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(2026, 1, 16, 9, 0, 0, TimeSpan.Zero));

    private readonly ProductCatalogApiFactory _factory = new();
    private readonly HttpClient _client;

    public ProductsEndpointsTests()
    {
        _client = _factory.CreateClient();
    }

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private IProductService ProductService => _factory.ProductService;

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Post_WithValidProduct_ReturnsCreatedWithLocationOfNewProduct()
    {
        ProductService.CreateAsync(Arg.Any<CreateProductRequest>(), Arg.Any<CancellationToken>()).Returns(Keyboard);
        var request = new { name = "Keyboard", description = "Mechanical", price = 49.99, stockAvailable = 10 };

        var response = await _client.PostAsJsonAsync("/api/products", request, CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/products/{ProductId}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(Keyboard, await response.Content.ReadFromJsonAsync<ProductResponse>(CancellationToken));
        await ProductService.Received(1).CreateAsync(
            Arg.Is<CreateProductRequest>(product =>
                product.Name == "Keyboard"
                && product.Description == "Mechanical"
                && product.Price == 49.99m
                && product.StockAvailable == 10),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [MemberData(nameof(InvalidProducts))]
    public async Task Post_WithInvalidProduct_ReturnsBadRequestNamingTheField(object request, string invalidField)
    {
        var response = await _client.PostAsJsonAsync("/api/products", request, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(CancellationToken);
        Assert.Contains(invalidField, problem!.Errors.Keys);
        Assert.Empty(ProductService.ReceivedCalls());
    }

    public static TheoryData<object, string> InvalidProducts => new()
    {
        { new { name = "", price = 1, stockAvailable = 1 }, "Name" },
        { new { name = new string('x', Product.NameMaxLength + 1), price = 1, stockAvailable = 1 }, "Name" },
        { new { name = "Keyboard", price = -1, stockAvailable = 1 }, "Price" },
        { new { name = "Keyboard", stockAvailable = 1 }, "Price" },
        { new { name = "Keyboard", price = 1, stockAvailable = -1 }, "StockAvailable" },
        { new { name = "Keyboard", price = 1 }, "StockAvailable" },
    };

    [Fact]
    public async Task GetAll_ReturnsProductsWithTheirAvailableStock()
    {
        ProductService.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns([Keyboard, Keyboard with { Id = 123457, StockAvailable = 0 }]);

        var products = await _client.GetFromJsonAsync<List<ProductResponse>>("/api/products", CancellationToken);

        Assert.Equal([10, 0], products!.Select(product => product.StockAvailable));
    }

    [Fact]
    public async Task GetById_WhenProductExists_ReturnsProduct()
    {
        ProductService.GetByIdAsync(ProductId, Arg.Any<CancellationToken>()).Returns(Keyboard);

        var product = await _client.GetFromJsonAsync<ProductResponse>($"/api/products/{ProductId}", CancellationToken);

        Assert.Equal(Keyboard, product);
    }

    [Fact]
    public async Task GetById_WhenProductDoesNotExist_ReturnsNotFoundProblem()
    {
        ProductService.GetByIdAsync(ProductId, Arg.Any<CancellationToken>())
            .ThrowsAsync(new ProductNotFoundException(ProductId));

        var response = await _client.GetAsync($"/api/products/{ProductId}", CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(CancellationToken);
        Assert.Equal("Product not found", problem!.Title);
        Assert.Equal($"Product with id {ProductId} was not found.", problem.Detail);
    }

    [Fact]
    public async Task Put_WithValidProduct_ReturnsUpdatedProduct()
    {
        ProductService.UpdateAsync(ProductId, Arg.Any<UpdateProductRequest>(), Arg.Any<CancellationToken>())
            .Returns(Keyboard);
        var request = new { name = "Keyboard", price = 49.99, stockAvailable = 10 };

        var response = await _client.PutAsJsonAsync($"/api/products/{ProductId}", request, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Keyboard, await response.Content.ReadFromJsonAsync<ProductResponse>(CancellationToken));
    }

    [Fact]
    public async Task Put_WithoutStock_ReturnsBadRequestInsteadOfResettingStock()
    {
        var request = new { name = "Keyboard", price = 49.99 };

        var response = await _client.PutAsJsonAsync($"/api/products/{ProductId}", request, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(ProductService.ReceivedCalls());
    }

    [Fact]
    public async Task Delete_WhenProductExists_ReturnsNoContent()
    {
        var response = await _client.DeleteAsync($"/api/products/{ProductId}", CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await ProductService.Received(1).DeleteAsync(ProductId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_WhenProductDoesNotExist_ReturnsNotFound()
    {
        ProductService.DeleteAsync(ProductId, Arg.Any<CancellationToken>())
            .ThrowsAsync(new ProductNotFoundException(ProductId));

        var response = await _client.DeleteAsync($"/api/products/{ProductId}", CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DecrementStock_ReturnsOkAndPassesIdAndQuantityFromTheUrl()
    {
        ProductService.DecrementStockAsync(ProductId, 4, Arg.Any<CancellationToken>())
            .Returns(Keyboard with { StockAvailable = 6 });

        var response = await _client.PutAsync($"/api/products/decrement-stock/{ProductId}/4", null, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<ProductResponse>(CancellationToken);
        Assert.Equal(6, product!.StockAvailable);
    }

    [Fact]
    public async Task DecrementStock_WhenStockIsInsufficient_ReturnsConflictProblem()
    {
        ProductService.DecrementStockAsync(ProductId, 40, Arg.Any<CancellationToken>())
            .ThrowsAsync(new InsufficientStockException(ProductId, 40));

        var response = await _client.PutAsync($"/api/products/decrement-stock/{ProductId}/40", null, CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(CancellationToken);
        Assert.Equal("Insufficient stock", problem!.Title);
    }

    [Fact]
    public async Task AddToStock_ReturnsOkAndPassesIdAndQuantityFromTheUrl()
    {
        ProductService.AddStockAsync(ProductId, 4, Arg.Any<CancellationToken>())
            .Returns(Keyboard with { StockAvailable = 14 });

        var response = await _client.PutAsync($"/api/products/add-to-stock/{ProductId}/4", null, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<ProductResponse>(CancellationToken);
        Assert.Equal(14, product!.StockAvailable);
    }

    [Theory]
    [InlineData("add-to-stock", "0")]
    [InlineData("add-to-stock", "-5")]
    [InlineData("decrement-stock", "0")]
    [InlineData("decrement-stock", "-5")]
    [InlineData("decrement-stock", "abc")]
    public async Task StockEndpoints_WithInvalidQuantity_ReturnBadRequest(string operation, string quantity)
    {
        var response = await _client.PutAsync(
            $"/api/products/{operation}/{ProductId}/{quantity}", null, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(ProductService.ReceivedCalls());
    }

    [Fact]
    public async Task UnexpectedFailure_ReturnsInternalServerErrorWithoutLeakingDetails()
    {
        ProductService.GetAllAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("secret connection details"));

        var response = await _client.GetAsync("/api/products", CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("secret", await response.Content.ReadAsStringAsync(CancellationToken));
    }
}
