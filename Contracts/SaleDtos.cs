namespace CazuelaChapina.Api.Contracts;

public record SaleLine(string Kind, Guid RefId, string Name, int Quantity, decimal UnitPrice);
public record CreateSaleDto(Guid? BranchId, List<SaleLine> Items);
public record SaleResponse(Guid Id, DateTime SoldAt, decimal Subtotal, decimal Tax, decimal Total);
