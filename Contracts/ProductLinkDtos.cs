namespace CazuelaChapina.Api.Contracts;

public record CreateProductLinkDto(Guid ProductId, Guid InventoryItemId, decimal UnitsPerSale);
public record UpdateProductLinkDto(decimal UnitsPerSale);
