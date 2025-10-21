namespace CazuelaChapina.Api.Domain;

public class SaleItem : BaseEntity
{
    public Guid SaleId { get; set; }
    public Sale Sale { get; set; } = default!;

    public string Kind { get; set; } = default!; // "tamal" | "bebida" | "combo"
    public Guid RefId { get; set; }              // Id del producto/combo
    public string Name { get; set; } = default!;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}
