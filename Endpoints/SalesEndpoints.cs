using Microsoft.EntityFrameworkCore;
using CazuelaChapina.Api.Contracts;
using CazuelaChapina.Api.Domain;
using CazuelaChapina.Api.Infrastructure;

namespace CazuelaChapina.Api.Endpoints;

public static class SalesEndpoints
{
    public static IEndpointRouteBuilder MapSales(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/sales").RequireAuthorization("CashierOrAbove");

        g.MapPost("/", async (ApplicationDbContext db, CreateSaleDto dto) =>
        {
            var sale = new Sale { BranchId = dto.BranchId };
            decimal subtotal = 0m;

            foreach (var line in dto.Items)
            {
                var lineTotal = line.UnitPrice * line.Quantity;
                sale.Items.Add(new SaleItem {
                    Kind = line.Kind.ToLowerInvariant(),
                    RefId = line.RefId,
                    Name = line.Name,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    LineTotal = lineTotal
                });
                subtotal += lineTotal;
            }

            sale.Subtotal = subtotal;
            sale.Tax = Math.Round(subtotal * 0.12m, 2);
            sale.Total = sale.Subtotal + sale.Tax;

            var productQuantities = dto.Items
                .Where(l => l.Kind.Equals("tamal", StringComparison.OrdinalIgnoreCase) ||
                            l.Kind.Equals("bebida", StringComparison.OrdinalIgnoreCase))
                .GroupBy(l => l.RefId)
                .ToDictionary(gp => gp.Key, gp => gp.Sum(x => x.Quantity));

            var neededPerInventory = new Dictionary<Guid, decimal>();

            foreach (var kv in productQuantities)
            {
                var productId = kv.Key;
                var qty = kv.Value;

                var links = await db.ProductInventoryLinks
                                    .Where(x => x.ProductId == productId)
                                    .ToListAsync();

                if (links.Count == 0) continue;

                foreach (var link in links)
                {
                    var need = link.UnitsPerSale * qty;
                    neededPerInventory.TryGetValue(link.InventoryItemId, out var acc);
                    neededPerInventory[link.InventoryItemId] = acc + need;
                }
            }

            if (neededPerInventory.Count > 0)
            {
                var invIds = neededPerInventory.Keys.ToList();
                var invItems = await db.InventoryItems.Where(i => invIds.Contains(i.Id)).ToListAsync();

                foreach (var inv in invItems)
                {
                    var need = neededPerInventory[inv.Id];
                    if (inv.Stock < need)
                        return Results.BadRequest($"Stock insuficiente para '{inv.Name}'. Necesario: {need}, Disponible: {inv.Stock}");
                }
            }

            using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                if (neededPerInventory.Count > 0)
                {
                    foreach (var pair in neededPerInventory)
                    {
                        var inv = await db.InventoryItems.FindAsync(pair.Key);
                        if (inv is null) return Results.BadRequest("Inventario no encontrado durante la venta");

                        inv.Stock -= pair.Value;
                        if (inv.Stock < 0) inv.Stock = 0;

                        db.StockMovements.Add(new StockMovement
                        {
                            InventoryItemId = inv.Id,
                            Type = MovimientoTipo.Salida,
                            Quantity = pair.Value,
                            UnitCost = inv.AvgCost,
                            Reason = "Venta",
                            BranchId = dto.BranchId
                        });
                    }
                }

                db.Sales.Add(sale);
                await db.SaveChangesAsync();
                await tx.CommitAsync();

                return Results.Created($"/api/v1/sales/{sale.Id}",
                    new { sale.Id, sale.SoldAt, sale.Subtotal, sale.Tax, sale.Total });
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        });

        g.MapGet("/daily", async (ApplicationDbContext db) =>
        {
            var today = DateTime.UtcNow.Date;
            var q = await db.Sales.Where(s => s.SoldAt >= today && s.SoldAt < today.AddDays(1))
                                  .Select(s => new { s.Id, s.SoldAt, s.Total })
                                  .ToListAsync();
            return Results.Ok(q);
        });

        return app;
    }
}
