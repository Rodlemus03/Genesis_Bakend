using Microsoft.EntityFrameworkCore;
using CazuelaChapina.Api.Contracts;
using CazuelaChapina.Api.Domain;
using CazuelaChapina.Api.Infrastructure;

namespace CazuelaChapina.Api.Endpoints;

public static class InventoryEndpoints
{
    public static IEndpointRouteBuilder MapInventory(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/inventory").RequireAuthorization("ManagerOrAbove");

        g.MapPost("/items", async (ApplicationDbContext db, CreateInventoryItemDto dto) =>
        {
            var item = new InventoryItem { Sku = dto.Sku, Name = dto.Name, Category = dto.Category, Unit = dto.Unit, Stock = 0, AvgCost = 0, BranchId = dto.BranchId };
            db.InventoryItems.Add(item);
            await db.SaveChangesAsync();

            if (dto.InitialStock > 0)
            {
                db.StockMovements.Add(new StockMovement {
                    InventoryItemId = item.Id, Type = MovimientoTipo.Entrada, Quantity = dto.InitialStock, UnitCost = dto.InitialUnitCost, Reason = "Inicial", BranchId = dto.BranchId
                });
                await db.SaveChangesAsync();
                item.Stock += dto.InitialStock;
                item.AvgCost = dto.InitialUnitCost;
                await db.SaveChangesAsync();
            }

            return Results.Created($"/api/v1/inventory/items/{item.Id}", item);
        });

        g.MapPost("/movements", async (ApplicationDbContext db, CreateStockMovementDto dto) =>
        {
            var item = await db.InventoryItems.FindAsync(dto.InventoryItemId);
            if (item is null) return Results.NotFound("Item no existe");

            db.StockMovements.Add(new StockMovement {
                InventoryItemId = dto.InventoryItemId, Type = dto.Type, Quantity = dto.Quantity, UnitCost = dto.UnitCost, Reason = dto.Reason, BranchId = dto.BranchId
            });

            if (dto.Type == MovimientoTipo.Entrada)
            {
                var totalCosto = (item.AvgCost * item.Stock) + (dto.UnitCost * dto.Quantity);
                var totalCant = item.Stock + dto.Quantity;
                item.AvgCost = totalCant <= 0 ? 0 : Math.Round(totalCosto / totalCant, 4);
                item.Stock += dto.Quantity;
            }
            else
            {
                item.Stock -= dto.Quantity;
                if (item.Stock < 0) item.Stock = 0;
            }

            await db.SaveChangesAsync();
            return Results.Ok(item);
        });

        g.MapGet("/items", async (ApplicationDbContext db) => await db.InventoryItems.AsNoTracking().ToListAsync());

        return app;
    }
}
