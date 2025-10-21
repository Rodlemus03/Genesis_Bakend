using Microsoft.EntityFrameworkCore;
using CazuelaChapina.Api.Contracts;
using CazuelaChapina.Api.Domain;
using CazuelaChapina.Api.Infrastructure;

namespace CazuelaChapina.Api.Endpoints;

public static class CombosEndpoints
{
    public static IEndpointRouteBuilder MapCombos(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/combos");

        g.MapGet("/", async (ApplicationDbContext db) =>
            await db.Combos.Include(x => x.Items).AsNoTracking().ToListAsync())
         .AllowAnonymous();

        g.MapGet("/{id:guid}", async (ApplicationDbContext db, Guid id) =>
        {
            var combo = await db.Combos.Include(c => c.Items).FirstOrDefaultAsync(c => c.Id == id);
            return combo is null ? Results.NotFound() : Results.Ok(combo);
        }).AllowAnonymous();

        g.MapPost("/", async (ApplicationDbContext db, CreateComboDto dto) =>
        {
            var c = new Combo { Code = dto.Code, Name = dto.Name, Description = dto.Description, Price = dto.Price, IsSeasonal = dto.IsSeasonal };
            foreach (var it in dto.Items)
                c.Items.Add(new ComboItem { ProductKind = it.ProductKind.ToLowerInvariant(), ProductId = it.ProductId, Quantity = it.Quantity });
            db.Combos.Add(c);
            await db.SaveChangesAsync();
            return Results.Created($"/api/v1/combos/{c.Id}", c);
        }).RequireAuthorization("ManagerOrAbove");

        g.MapPut("/{id:guid}", async (ApplicationDbContext db, Guid id, CreateComboDto dto) =>
        {
            var c = await db.Combos.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            c.Code = dto.Code; c.Name = dto.Name; c.Description = dto.Description; c.Price = dto.Price; c.IsSeasonal = dto.IsSeasonal;
            // Simple replace de items
            db.ComboItems.RemoveRange(c.Items);
            c.Items.Clear();
            foreach (var it in dto.Items)
                c.Items.Add(new ComboItem { ProductKind = it.ProductKind.ToLowerInvariant(), ProductId = it.ProductId, Quantity = it.Quantity });
            c.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("ManagerOrAbove");

        g.MapDelete("/{id:guid}", async (ApplicationDbContext db, Guid id) =>
        {
            var c = await db.Combos.FindAsync(id);
            if (c is null) return Results.NotFound();
            db.Combos.Remove(c);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("AdminOnly");

        return app;
    }
}
