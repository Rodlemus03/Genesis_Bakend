using Microsoft.EntityFrameworkCore;
using CazuelaChapina.Api.Contracts;
using CazuelaChapina.Api.Domain;
using CazuelaChapina.Api.Infrastructure;

namespace CazuelaChapina.Api.Endpoints;

public static class BebidasEndpoints
{
    public static IEndpointRouteBuilder MapBebidas(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/bebidas");

        g.MapGet("/", async (ApplicationDbContext db) =>
            await db.Bebidas.AsNoTracking().ToListAsync())
         .AllowAnonymous();

        g.MapGet("/{id:guid}", async (ApplicationDbContext db, Guid id) =>
            await db.Bebidas.FindAsync(id) is Bebida b ? Results.Ok(b) : Results.NotFound())
         .AllowAnonymous();

        g.MapPost("/", async (ApplicationDbContext db, CreateBebidaDto dto) =>
        {
            var b = new Bebida { Name = dto.Name, BasePrice = dto.BasePrice, Tipo = dto.Tipo, Endulzante = dto.Endulzante, Topping = dto.Topping, Tamanio = dto.Tamanio };
            db.Bebidas.Add(b);
            await db.SaveChangesAsync();
            return Results.Created($"/api/v1/bebidas/{b.Id}", b);
        }).RequireAuthorization("ManagerOrAbove");

        g.MapPut("/{id:guid}", async (ApplicationDbContext db, Guid id, CreateBebidaDto dto) =>
        {
            var b = await db.Bebidas.FindAsync(id);
            if (b is null) return Results.NotFound();
            b.Name = dto.Name; b.BasePrice = dto.BasePrice; b.Tipo = dto.Tipo; b.Endulzante = dto.Endulzante; b.Topping = dto.Topping; b.Tamanio = dto.Tamanio;
            b.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("ManagerOrAbove");

        g.MapDelete("/{id:guid}", async (ApplicationDbContext db, Guid id) =>
        {
            var b = await db.Bebidas.FindAsync(id);
            if (b is null) return Results.NotFound();
            db.Bebidas.Remove(b);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("AdminOnly");

        return app;
    }
}
