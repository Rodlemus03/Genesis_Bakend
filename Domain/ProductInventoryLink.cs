namespace CazuelaChapina.Api.Domain;

public class ProductInventoryLink : BaseEntity
{
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = default!;

    public Guid InventoryItemId { get; set; }
    public InventoryItem InventoryItem { get; set; } = default!;

    // Unidades de inventario que consume UNA unidad vendida de este producto
    public decimal UnitsPerSale { get; set; } = 1m;
}
