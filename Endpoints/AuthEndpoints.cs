using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using CazuelaChapina.Api.Infrastructure;
using CazuelaChapina.Api.Services;
using CazuelaChapina.Api.Contracts;
using CazuelaChapina.Api.Domain;

namespace CazuelaChapina.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuth(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/auth"); // público

        g.MapPost("/register", async (ApplicationDbContext db, RegisterRequest req) =>
        {
            var exists = await db.Users.AnyAsync(u => u.Email == req.Email);
            if (exists) return Results.Conflict("Email ya registrado");
            var user = new User { Email = req.Email, PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password), Role = req.Role };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            return Results.Created($"/api/v1/users/{user.Id}", new { user.Id, user.Email, user.Role });
        });

        g.MapPost("/login", async (ApplicationDbContext db, ITokenService tokens, IConfiguration cfg, LoginRequest req) =>
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == req.Email);
            if (user is null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
                return Results.Unauthorized();

            var jwt = tokens.Create(user.Email, user.Role, cfg["Jwt:Issuer"]!, cfg["Jwt:Audience"]!, cfg["Jwt:Key"]!);
            return Results.Ok(new AuthResponse(jwt, user.Email, user.Role));
        });

        return app;
    }
}
