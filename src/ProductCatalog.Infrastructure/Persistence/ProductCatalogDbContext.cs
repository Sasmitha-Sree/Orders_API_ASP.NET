using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain.Products;

namespace ProductCatalog.Infrastructure.Persistence;

public sealed class ProductCatalogDbContext(DbContextOptions<ProductCatalogDbContext> options) : DbContext(options)
{
    /// <summary>
    /// Database sequence that issues product ids. Being a single, atomic source shared by every application
    /// instance, it can never hand out the same id twice.
    /// </summary>
    public const string ProductIdSequenceName = "ProductIdSequence";

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Bounded to six digits and non-cyclic: once the range is used up the sequence fails instead of
        // wrapping around and reissuing ids.
        modelBuilder.HasSequence<int>(ProductIdSequenceName)
            .StartsAt(Product.MinId)
            .IncrementsBy(1)
            .HasMin(Product.MinId)
            .HasMax(Product.MaxId)
            .IsCyclic(false);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProductCatalogDbContext).Assembly);
    }
}
