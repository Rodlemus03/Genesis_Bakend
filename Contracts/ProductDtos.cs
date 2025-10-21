using CazuelaChapina.Api.Domain;

namespace CazuelaChapina.Api.Contracts;

public record CreateTamalDto(string Name, decimal BasePrice, Masa Masa, Relleno Relleno, Envoltura Envoltura, Picante Picante);
public record CreateBebidaDto(string Name, decimal BasePrice, BebidaTipo Tipo, Endulzante Endulzante, Topping Topping, string Tamanio);

public record CreateComboItemDto(string ProductKind, Guid ProductId, int Quantity);
public record CreateComboDto(string Code, string Name, string? Description, decimal Price, bool IsSeasonal, List<CreateComboItemDto> Items);
