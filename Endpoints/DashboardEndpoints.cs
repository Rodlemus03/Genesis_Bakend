using Microsoft.EntityFrameworkCore;
using CazuelaChapina.Api.Infrastructure;
using CazuelaChapina.Api.Domain;

namespace CazuelaChapina.Api.Endpoints;

public static class DashboardEndpoints
{
    public static IEndpointRouteBuilder MapDashboard(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/dashboard");

        g.MapGet("/kpis", async (ApplicationDbContext db) =>
        {
            var now = DateTime.UtcNow;
            var today = now.Date;
            var firstOfMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var nextMonth = firstOfMonth.AddMonths(1);

            // 5.1 Ventas diarias y mensuales
            var ventasDiarias = await db.Sales
                .Where(s => s.SoldAt.Date == today)
                .SumAsync(s => (decimal?)s.Total) ?? 0m;

            var ventasMensuales = await db.Sales
                .Where(s => s.SoldAt >= firstOfMonth && s.SoldAt < nextMonth)
                .SumAsync(s => (decimal?)s.Total) ?? 0m;

            // 5.2 Tamales más vendidos
            var tamalesTop = await db.SaleItems
                .Where(i => i.Kind == "tamal")
                .GroupBy(i => i.Name)
                .Select(g => new { name = g.Key, total = g.Sum(x => x.Quantity) })
                .OrderByDescending(x => x.total)
                .Take(5)
                .ToListAsync();

            // 5.3 Bebidas preferidas por horario (mañana/tarde/noche)
            var bebidasPorHorario = await db.SaleItems
                .Where(i => i.Kind == "bebida")
                .Join(db.Sales, i => i.SaleId, s => s.Id, (i, s) => new { i.Name, s.SoldAt })
                .ToListAsync();

            var agrupadas = bebidasPorHorario
                .GroupBy(b =>
                {
                    var hour = b.SoldAt.Hour;
                    if (hour < 12) return "Mañana";
                    else if (hour < 18) return "Tarde";
                    else return "Noche";
                })
                .ToDictionary(
                    g => g.Key,
                    g => g.GroupBy(x => x.Name).Select(sg => new { name = sg.Key, count = sg.Count() }).OrderByDescending(x => x.count)
                );

            // 5.4 Proporción picante vs no picante
            var tamalesPicantes = await db.Tamales.CountAsync(t => t.Picante != Picante.Sin);
            var tamalesNoPicantes = await db.Tamales.CountAsync(t => t.Picante == Picante.Sin);
            var totalT = tamalesPicantes + tamalesNoPicantes;
            var propPicante = totalT == 0 ? 0 : (decimal)tamalesPicantes / totalT * 100m;
            var propNoPicante = totalT == 0 ? 0 : 100m - propPicante;

            // 5.5 Utilidades por línea (ventas - costo)
            var utilidades = await db.SaleItems
                .GroupBy(i => i.Kind)
                .Select(g => new
                {
                    linea = g.Key,
                    ingresos = g.Sum(x => x.LineTotal),
                    costo = g.Sum(x => (decimal?)x.Quantity * 3.5m ?? 0m),
                })
                .ToListAsync();

            var utilidadPorLinea = utilidades.Select(u => new
            {
                u.linea,
                utilidad = Math.Round(u.ingresos - u.costo, 2)
            });

            // 5.6 Desperdicio materias primas (stock inicial - actual)
            var desperdicio = await db.StockMovements
                .Where(m => m.Type == MovimientoTipo.Salida && m.Reason.Contains("Desperdicio"))
                .GroupBy(m => m.InventoryItemId)
                .Select(g => new
                {
                    itemId = g.Key,
                    total = g.Sum(x => x.Quantity)
                }).ToListAsync();

            return Results.Ok(new
            {
                ventasDiarias,
                ventasMensuales,
                tamalesTop,
                bebidasPorHorario = agrupadas,
                picante = new { picante = propPicante, noPicante = propNoPicante },
                utilidadPorLinea,
                desperdicio
            });
        });

        return app;
    }
}
