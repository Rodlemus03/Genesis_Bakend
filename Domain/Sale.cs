namespace CazuelaChapina.Api.Domain;

public class Sale : BaseEntity
{
    public DateTime SoldAt { get; set; } = DateTime.UtcNow;
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }

    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }

    public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();
}
