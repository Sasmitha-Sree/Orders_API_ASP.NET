namespace ProductCatalog.Application.Products;

/// <summary>
/// Issues product ids that are unique across every running instance of the application.
/// </summary>
public interface IProductIdGenerator
{
    /// <summary>Returns the next unused six-digit product id.</summary>
    Task<int> NextIdAsync(CancellationToken cancellationToken);
}
