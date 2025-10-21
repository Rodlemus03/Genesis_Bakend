namespace CazuelaChapina.Api.Domain;

public class Branch : BaseEntity
{
    public string Name { get; set; } = default!;
    public string? Address { get; set; }
}
