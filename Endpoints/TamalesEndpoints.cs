using Microsoft.EntityFrameworkCore;
using CazuelaChapina.Api.Contracts;
using CazuelaChapina.Api.Domain;
using CazuelaChapina.Api.Infrastructure;

namespace CazuelaChapina.Api.Endpoints;

public static class TamalesEndpoints
{
    public static IEndpointRouteBuilder MapTamales(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/tamales");

        // GET abiertos para catálogo
        g.MapGet("/", async (ApplicationDbContext db) =>
            await db.Tamales.AsNoTracking().ToListAsync())
         .AllowAnonymous();

        g.MapGet("/{id:guid}", async (ApplicationDbContext db, Guid id) =>
            await db.Tamales.FindAsync(id) is Tamal t ? Results.Ok(t) : Results.NotFound())
         .AllowAnonymous();

        // Mutaciones protegidas
        g.MapPost("/", async (ApplicationDbContext db, CreateTamalDto dto) =>
        {
            var t = new Tamal {
                Name = dto.Name, BasePrice = dto.BasePrice,
                Masa = dto.Masa, Relleno = dto.Relleno, Envoltura = dto.Envoltura, Picante = dto.Picante
            };
            db.Tamales.Add(t);
            await db.SaveChangesAsync();
            return Results.Created($"/api/v1/tamales/{t.Id}", t);
        }).RequireAuthorization("ManagerOrAbove");

        g.MapPut("/{id:guid}", async (ApplicationDbContext db, Guid id, CreateTamalDto dto) =>
        {
            var t = await db.Tamales.FindAsync(id);
            if (t is null) return Results.NotFound();
            t.Name = dto.Name; t.BasePrice = dto.BasePrice; t.Masa = dto.Masa; t.Relleno = dto.Relleno; t.Envoltura = dto.Envoltura; t.Picante = dto.Picante;
            t.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("ManagerOrAbove");

        g.MapDelete("/{id:guid}", async (ApplicationDbContext db, Guid id) =>
        {
            var t = await db.Tamales.FindAsync(id);
            if (t is null) return Results.NotFound();
            db.Tamales.Remove(t);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization("AdminOnly");

        return app;
    }
}
