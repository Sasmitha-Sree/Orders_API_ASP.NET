using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using ProductCatalog.Application.Products;

namespace ProductCatalog.UnitTests.Api;

/// <summary>
/// Hosts the real HTTP pipeline (routing, model validation, exception handling) in memory with the
/// application service replaced by a substitute, so no database is needed.
/// </summary>
public sealed class ProductCatalogApiFactory : WebApplicationFactory<Program>
{
    public IProductService ProductService { get; } = Substitute.For<IProductService>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Any environment other than Development keeps migrations from running at startup.
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IProductService>();
            services.AddSingleton(ProductService);
        });
    }
}
