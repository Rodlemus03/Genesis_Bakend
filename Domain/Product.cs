namespace CazuelaChapina.Api.Domain;

public abstract class Product : BaseEntity
{
    public string Name { get; set; } = default!;
    public decimal BasePrice { get; set; }
    public bool Active { get; set; } = true;
}
