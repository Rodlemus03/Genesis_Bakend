using Microsoft.EntityFrameworkCore;
using CazuelaChapina.Api.Infrastructure;
using CazuelaChapina.Api.Services;

namespace CazuelaChapina.Api.Endpoints;

public static class AiEndpoints
{
    public record ChatMessage(string role, string content);
    public record ChatRequest(List<ChatMessage> messages, string? mode);
    public record ChatResponse(string reply);

    public static IEndpointRouteBuilder MapAi(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/ai");

        g.MapGet("/ping", () => Results.Ok(new { ok = true, msg = "AI endpoint activo" }))
         .WithTags("AI");

        // Lista de modelos visibles para tu clave
        g.MapGet("/models", async (OpenRouterClient orc, CancellationToken ct) =>
        {
            try
            {
                var models = await orc.ListModelsAsync(ct);
                return Results.Ok(new { count = models.Count, models });
            }
            catch (HttpRequestException ex)
            {
                return Results.Problem(title: "Error llamando a OpenRouter /models", detail: ex.Message, statusCode: 502);
            }
        }).WithTags("AI");

        g.MapGet("/config", (IConfiguration cfg) =>
        {
            bool hasEnv  = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OPENROUTER_API_KEY"));
            bool hasRoot = !string.IsNullOrWhiteSpace(cfg["OPENROUTER_API_KEY"]);
            bool hasSec  = !string.IsNullOrWhiteSpace(cfg["OpenRouter:ApiKey"]);
            var modelCfg = Environment.GetEnvironmentVariable("OPENROUTER_MODEL") ??
                           cfg["OPENROUTER_MODEL"] ??
                           cfg["OpenRouter:Model"];
            return Results.Ok(new
            {
                env_OPENROUTER_API_KEY = hasEnv,
                cfg_OPENROUTER_API_KEY = hasRoot,
                cfg_OpenRouter_ApiKey  = hasSec,
                model = modelCfg
            });
        }).WithTags("AI");

        g.MapPost("/chat", async (
            ChatRequest body,
            OpenRouterClient orc,
            ApplicationDbContext db,
            IConfiguration cfg,
            CancellationToken ct) =>
        {
            try
            {
                var msgs = body.messages ?? new List<ChatMessage>();

                if (string.Equals(body.mode, "advisor", StringComparison.OrdinalIgnoreCase))
                {
                    var now = DateTime.UtcNow;
                    var firstMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                    var nextMonth = firstMonth.AddMonths(1);

                    var ventasHoy = await db.Sales
                        .Where(s => s.SoldAt.Date == now.Date)
                        .SumAsync(s => (decimal?)s.Total) ?? 0m;

                    var ventasMes = await db.Sales
                        .Where(s => s.SoldAt >= firstMonth && s.SoldAt < nextMonth)
                        .SumAsync(s => (decimal?)s.Total) ?? 0m;

                    var systemMsg =
                        $"Eres un asesor de negocio de una tamalería. " +
                        $"Datos actuales: ventas_hoy={ventasHoy}, ventas_mes={ventasMes}. " +
                        $"Da consejos accionables (costos, combos, precios, inventario). Responde corto y claro.";

                    msgs.Insert(0, new ChatMessage("system", systemMsg));
                }

                // Lee el modelo desde env o appsettings; fallback a uno free común
                var model = Environment.GetEnvironmentVariable("OPENROUTER_MODEL")
                            ?? cfg["OPENROUTER_MODEL"]
                            ?? cfg["OpenRouter:Model"]
                            ?? "google/gemma-2-9b-it:free";

                var payload = new
                {
                    model,
                    messages = msgs.Select(m => new { role = m.role, content = m.content }).ToArray(),
                    temperature = 0.2
                };

                var reply = await orc.ChatAsync(payload, ct);
                return Results.Ok(new ChatResponse(reply));
            }
            catch (HttpRequestException ex)
            {
                return Results.Problem(title: "Error llamando a OpenRouter", detail: ex.Message, statusCode: 502);
            }
        })
        .WithTags("AI")
        .Produces<ChatResponse>(200)
        .ProducesProblem(502);

        return app;
    }
}
