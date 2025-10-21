using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using CazuelaChapina.Api.Endpoints;
using CazuelaChapina.Api.Infrastructure;
using CazuelaChapina.Api.Services;
using CazuelaChapina.Api.Domain;
using CazuelaChapina.Api.Seeds;


AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
AppContext.SetSwitch("Npgsql.DisableDateTimeInfinityConversions", true);
var builder = WebApplication.CreateBuilder(args);

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// DbContext
builder.Services.AddDbContext<ApplicationDbContext>(opt =>
{
    var cs = builder.Configuration.GetConnectionString("Default")!;
    opt.UseNpgsql(cs);
});

// Servicios
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<PricingService>();
builder.Services.AddSingleton<CacheService>();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddHttpClient<OpenRouterClient>();

// JSON: evitar ciclos y no escribir nulls
builder.Services.ConfigureHttpJsonOptions(opts =>
{
    opts.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    opts.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

// JWT
var jwt = builder.Configuration.GetSection("Jwt");
var key = jwt["Key"];
var issuer = jwt["Issuer"];
var audience = jwt["Audience"];

if (string.IsNullOrWhiteSpace(key))
    throw new InvalidOperationException("Jwt:Key is required (min 32 chars).");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key!)),

            // Sólo valida issuer/audience si están configurados
            ValidateIssuer = !string.IsNullOrWhiteSpace(issuer),
            ValidIssuer = issuer,

            ValidateAudience = !string.IsNullOrWhiteSpace(audience),
            ValidAudience = audience,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(2)
        };
    });

// Autorización (roles)
builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("AdminOnly", p => p.RequireRole(Roles.Admin));
    opts.AddPolicy("ManagerOrAbove", p => p.RequireRole(Roles.Admin, Roles.Manager));
    opts.AddPolicy("CashierOrAbove", p => p.RequireRole(Roles.Admin, Roles.Manager, Roles.Cashier));
});

// CORS para el frontend (Vite)
builder.Services.AddCors(o =>
{
    o.AddPolicy("default", p => p
        .AllowAnyOrigin()
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

app.UseCors("default");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

// Versionado por prefijo /api/v1
app.MapAuth();
app.MapTamales();
app.MapBebidas();
app.MapCombos();
app.MapInventory();
app.MapSales();
app.MapDashboard();
app.MapProductLinks();
app.MapAi();
// Seed de datos de desarrollo
await DevSeeder.SeedAsync(app);

app.Run();
