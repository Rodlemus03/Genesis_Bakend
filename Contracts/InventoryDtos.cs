using CazuelaChapina.Api.Domain;

namespace CazuelaChapina.Api.Contracts;

public record CreateInventoryItemDto(string Sku, string Name, InventarioCategoria Category, string Unit, decimal InitialStock, decimal InitialUnitCost, Guid? BranchId);
public record CreateStockMovementDto(Guid InventoryItemId, MovimientoTipo Type, decimal Quantity, decimal UnitCost, string? Reason, Guid? BranchId);
