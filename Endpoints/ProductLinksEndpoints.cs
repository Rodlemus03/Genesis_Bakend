using Microsoft.EntityFrameworkCore;
using CazuelaChapina.Api.Contracts;
using CazuelaChapina.Api.Domain;
using CazuelaChapina.Api.Infrastructure;

namespace CazuelaChapina.Api.Endpoints;

public static class ProductLinksEndpoints
{
    public static IEndpointRouteBuilder MapProductLinks(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/product-links").RequireAuthorization("ManagerOrAbove");

        g.MapPost("/", async (ApplicationDbContext db, CreateProductLinkDto dto) =>
        {
            var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == dto.ProductId);
            var inv  = await db.InventoryItems.FirstOrDefaultAsync(i => i.Id == dto.InventoryItemId);
            if (prod is null || inv is null) return Results.NotFound("Producto o Inventario no existe");

            var exists = await db.ProductInventoryLinks.AnyAsync(x => x.ProductId == dto.ProductId && x.InventoryItemId == dto.InventoryItemId);
            if (exists) return Results.Conflict("El vínculo ya existe");

            var link = new ProductInventoryLink
            {
                ProductId = dto.ProductId,
                InventoryItemId = dto.InventoryItemId,
                UnitsPerSale = dto.UnitsPerSale
            };
            db.ProductInventoryLinks.Add(link);
            await db.SaveChangesAsync();
            return Results.Created($"/api/v1/product-links/{link.Id}", link);
        });

        g.MapGet("/by-product/{productId:guid}", async (ApplicationDbContext db, Guid productId) =>
        {
            var links = await db.ProductInventoryLinks
                                .Include(l => l.InventoryItem)
                                .Where(l => l.ProductId == productId)
                                .AsNoTracking()
                                .ToListAsync();
            return Results.Ok(links);
        });

        g.MapPut("/{id:guid}", async (ApplicationDbContext db, Guid id, UpdateProductLinkDto dto) =>
        {
            var link = await db.ProductInventoryLinks.FindAsync(id);
            if (link is null) return Results.NotFound();
            link.UnitsPerSale = dto.UnitsPerSale;
            link.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        g.MapDelete("/{id:guid}", async (ApplicationDbContext db, Guid id) =>
        {
            var link = await db.ProductInventoryLinks.FindAsync(id);
            if (link is null) return Results.NotFound();
            db.ProductInventoryLinks.Remove(link);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        return app;
    }
}
