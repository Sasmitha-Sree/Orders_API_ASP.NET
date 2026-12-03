using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ProductCatalog.Application.Products;
using ProductCatalog.Domain.Products;

namespace ProductCatalog.Infrastructure.Persistence;

/// <summary>
/// Issues product ids from a SQL Server sequence. The database hands out each value exactly once, so ids stay
/// unique no matter how many application instances request them at the same time.
/// </summary>
internal sealed class SequenceProductIdGenerator(ProductCatalogDbContext context) : IProductIdGenerator
{
    private const string NextIdSql =
        $"SELECT NEXT VALUE FOR [{ProductCatalogDbContext.ProductIdSequenceName}] AS [Value]";

    // SQL Server error raised when a non-cyclic sequence has reached its maximum value.
    private const int SequenceExhaustedErrorNumber = 11728;

    public async Task<int> NextIdAsync(CancellationToken cancellationToken)
    {
        try
        {
            // The query is materialized as-is: NEXT VALUE FOR is not allowed inside the subquery that EF Core
            // would generate if further LINQ operators were composed over it.
            var ids = await context.Database.SqlQueryRaw<int>(NextIdSql).ToListAsync(cancellationToken);
            return ids.Single();
        }
        catch (SqlException exception) when (exception.Number == SequenceExhaustedErrorNumber)
        {
            throw new ProductIdRangeExhaustedException(exception);
        }
    }
}
