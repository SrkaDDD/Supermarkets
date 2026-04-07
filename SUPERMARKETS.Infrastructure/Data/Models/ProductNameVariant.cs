namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class ProductNameVariant
{
    public int Id { get; set; }

    public int ProductNameId { get; set; }

    public string Variant { get; set; } = null!;

    // Computed persisted column: dbo.NormalizeProductName(Variant)
    public string? NormalizedVariant { get; set; }

    public virtual ProductName ProductName { get; set; } = null!;
}
