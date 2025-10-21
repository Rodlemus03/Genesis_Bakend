namespace CazuelaChapina.Api.Domain;

public class StockMovement : BaseEntity
{
    public Guid InventoryItemId { get; set; }
    public InventoryItem InventoryItem { get; set; } = default!;
    public MovimientoTipo Type { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public string? Reason { get; set; }
    public Guid? BranchId { get; set; }
}
