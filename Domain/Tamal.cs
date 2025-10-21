namespace CazuelaChapina.Api.Domain;

public class Tamal : Product
{
    public int UnidadPorcion { get; set; } = 1; // pieza
    public Masa Masa { get; set; }
    public Relleno Relleno { get; set; }
    public Envoltura Envoltura { get; set; }
    public Picante Picante { get; set; }
    // Presentaciones: unidad, media docena (6), docena (12) se calcularán por lógica de precios
}
