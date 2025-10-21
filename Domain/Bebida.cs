namespace CazuelaChapina.Api.Domain;

public class Bebida : Product
{
    public BebidaTipo Tipo { get; set; }
    public Endulzante Endulzante { get; set; }
    public Topping Topping { get; set; }
    public string Tamanio { get; set; } = "12oz"; // "12oz" o "1L"
}
