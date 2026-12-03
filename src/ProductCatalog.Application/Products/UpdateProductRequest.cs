using System.ComponentModel.DataAnnotations;
using ProductCatalog.Domain.Products;

namespace ProductCatalog.Application.Products;

/// <summary>
/// Full replacement of a product's editable fields. Every required field must be supplied.
/// </summary>
public sealed record UpdateProductRequest
{
    [Required]
    [StringLength(Product.NameMaxLength)]
    public string Name { get; init; } = string.Empty;

    [StringLength(Product.DescriptionMaxLength)]
    public string? Description { get; init; }

    [Required]
    [Range(typeof(decimal), ProductLimits.MinPrice, ProductLimits.MaxPrice, ParseLimitsInInvariantCulture = true)]
    public decimal? Price { get; init; }

    [Required]
    [Range(0, int.MaxValue)]
    public int? StockAvailable { get; init; }
}
