using System.Text.Json.Serialization;

namespace CazuelaChapina.Api.Domain;

public class ComboItem : BaseEntity
{
    public Guid ComboId { get; set; }
    [JsonIgnore]
    public Combo Combo { get; set; } = default!;

    public Guid? ProductId { get; set; }               // Tamal/Bebida concreto
    public string ProductKind { get; set; } = default!; // "tamal" | "bebida"
    public int Quantity { get; set; }
}
