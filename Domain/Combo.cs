namespace CazuelaChapina.Api.Domain;

public class Combo : BaseEntity
{
    public string Code { get; set; } = default!;        // p.ej. FIESTA_PATRONAL
    public string Name { get; set; } = default!;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public bool Active { get; set; } = true;
    public bool IsSeasonal { get; set; } = false;       // permite editar en producción
    public ICollection<ComboItem> Items { get; set; } = new List<ComboItem>();
}
