namespace CazuelaChapina.Api.Domain;

public class InventoryItem : BaseEntity
{
    public string Sku { get; set; } = default!;
    public string Name { get; set; } = default!;
    public InventarioCategoria Category { get; set; }
    public decimal Stock { get; set; }
    public string Unit { get; set; } = "kg"; // kg, und, L, etc.
    public decimal AvgCost { get; set; }      // costo promedio ponderado
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
}
