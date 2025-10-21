using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using CazuelaChapina.Api.Domain;
using CazuelaChapina.Api.Infrastructure;

namespace CazuelaChapina.Api.Seeds;

public static class DevSeeder
{
    public static async Task SeedAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // ========= Usuarios =========
        if (!await db.Users.AnyAsync())
        {
            db.Users.AddRange(
                new User { Email = "admin@cazuela.local",   PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),   Role = Roles.Admin },
                new User { Email = "manager@cazuela.local", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Manager123!"), Role = Roles.Manager },
                new User { Email = "cashier@cazuela.local", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Cashier123!"), Role = Roles.Cashier }
            );
            await db.SaveChangesAsync();
        }

        // ========= Sucursal (ya existe por migración: "Central") =========
        var branchCentral = await db.Branches.FirstAsync(b => b.Name == "Central");

        // ========= Helpers =========
        async Task<InventoryItem> EnsureInv(string sku, string name, InventarioCategoria cat, string unit, decimal initialStock, decimal avgCost)
        {
            var it = await db.InventoryItems.FirstOrDefaultAsync(i => i.Sku == sku);
            if (it is null)
            {
                it = new InventoryItem
                {
                    Sku = sku,
                    Name = name,
                    Category = cat,
                    Unit = unit,
                    Stock = 0m,
                    AvgCost = avgCost,
                    BranchId = branchCentral.Id
                };
                db.InventoryItems.Add(it);
                await db.SaveChangesAsync();

                // Entrada inicial
                db.StockMovements.Add(new StockMovement
                {
                    InventoryItemId = it.Id,
                    Type = MovimientoTipo.Entrada,
                    Quantity = initialStock,
                    UnitCost = avgCost,
                    Reason = "Inicial (seed)",
                    BranchId = branchCentral.Id
                });
                it.Stock += initialStock;
                await db.SaveChangesAsync();
            }
            return it;
        }

        async Task<Tamal> EnsureTamal(string name, Masa masa, Relleno relleno, Envoltura env, Picante pic, decimal price)
        {
            var t = await db.Tamales.FirstOrDefaultAsync(x => x.Name == name);
            if (t is null)
            {
                t = new Tamal
                {
                    Name = name,
                    BasePrice = price,
                    Masa = masa,
                    Relleno = relleno,
                    Envoltura = env,
                    Picante = pic
                };
                db.Tamales.Add(t);
                await db.SaveChangesAsync();
            }
            return t;
        }

        async Task<Bebida> EnsureBebida(string name, BebidaTipo tipo, Endulzante end, Topping top, string size, decimal price)
        {
            var b = await db.Bebidas.FirstOrDefaultAsync(x => x.Name == name);
            if (b is null)
            {
                b = new Bebida
                {
                    Name = name,
                    BasePrice = price,
                    Tipo = tipo,
                    Endulzante = end,
                    Topping = top,
                    Tamanio = size
                };
                db.Bebidas.Add(b);
                await db.SaveChangesAsync();
            }
            return b;
        }

        async Task EnsureLink(Guid productId, Guid invId, decimal unitsPerSale)
        {
            var link = await db.ProductInventoryLinks.FirstOrDefaultAsync(l => l.ProductId == productId && l.InventoryItemId == invId);
            if (link is null)
            {
                db.ProductInventoryLinks.Add(new ProductInventoryLink
                {
                    ProductId = productId,
                    InventoryItemId = invId,
                    UnitsPerSale = unitsPerSale
                });
                await db.SaveChangesAsync();
            }
        }

        // ========= Inventario base =========
        var invTamalUnidad = await EnsureInv("TAMAL-UND", "Unidad Tamal (materia prima totalizada)", InventarioCategoria.MateriaPrima, "und", 300m, 3.50m);
        var invBebida12oz  = await EnsureInv("BEBIDA-12OZ", "Base bebida 12oz (insumo)",          InventarioCategoria.MateriaPrima, "und", 250m, 2.00m);
        var invBebida1L    = await EnsureInv("BEBIDA-1L",    "Base bebida 1L (insumo)",            InventarioCategoria.MateriaPrima, "und", 100m, 6.50m);

        // (Ejemplo extra de insumo genérico)
        var invDulce       = await EnsureInv("DULCE-UND",    "Dulce típico",                        InventarioCategoria.MateriaPrima, "und", 150m, 12.00m);

        // ========= Productos =========
        // Tamales
        var tRojoCerdo     = await EnsureTamal("Tamal rojo cerdo",
                                Masa.MaizAmarillo, Relleno.RecadoRojoCerdo, Envoltura.HojaPlatano, Picante.Chapin, 12m);
        var tNegroPollo    = await EnsureTamal("Tamal negro pollo",
                                Masa.MaizBlanco, Relleno.ChipilinVeg, Envoltura.HojaPlatano, Picante.Sin, 13m);
        var tChipilinQueso = await EnsureTamal("Tamal chipilín queso",
                                Masa.MaizBlanco, Relleno.NegroPollo, Envoltura.TusaMaiz, Picante.Suave, 11m);

        // Bebidas (12oz y 1L)
        var bAtolElote12   = await EnsureBebida("Atol de elote 12oz",
                                BebidaTipo.AtolElote, Endulzante.Panela, Topping.Canela, "12oz", 10m);
        var bAtolArroz1L   = await EnsureBebida("Atol de arroz 1L",
                                BebidaTipo.AtoleShuco, Endulzante.Miel, Topping.Malvaviscos, "1L", 28m);

        // ========= Vínculos producto ⇄ inventario =========
        await EnsureLink(tRojoCerdo.Id,      invTamalUnidad.Id, 1m);
        await EnsureLink(tNegroPollo.Id,     invTamalUnidad.Id, 1m);
        await EnsureLink(tChipilinQueso.Id,  invTamalUnidad.Id, 1m);

        await EnsureLink(bAtolElote12.Id,    invBebida12oz.Id,  1m);
        await EnsureLink(bAtolArroz1L.Id,    invBebida1L.Id,    1m);

        // ========= Combos =========
        // 3.1 Familiar “Fiesta Patronal”
        if (!await db.Combos.AnyAsync(c => c.Code == "FIESTA_PATRONAL"))
        {
            var c1 = new Combo
            {
                Code = "FIESTA_PATRONAL",
                Name = "Combo Fiesta Patronal",
                Description = "2 tamales rojos + 2 atoles 12oz",
                Price = 40m,
                IsSeasonal = true,
                Active = true
            };
            c1.Items.Add(new ComboItem { ProductKind = "tamal",  ProductId = tRojoCerdo.Id,  Quantity = 2 });
            c1.Items.Add(new ComboItem { ProductKind = "bebida", ProductId = bAtolElote12.Id, Quantity = 2 });
            db.Combos.Add(c1);
            await db.SaveChangesAsync();
        }

        // 3.2 Eventos “Madrugada del 24”
        if (!await db.Combos.AnyAsync(c => c.Code == "MADRUGADA_24"))
        {
            var c2 = new Combo
            {
                Code = "MADRUGADA_24",
                Name = "Combo Eventos Madrugada del 24",
                Description = "12 tamales + 2 jarros 1L",
                Price = 220m,
                IsSeasonal = false,
                Active = true
            };
            c2.Items.Add(new ComboItem { ProductKind = "tamal",  ProductId = tRojoCerdo.Id,  Quantity = 12 });
            c2.Items.Add(new ComboItem { ProductKind = "bebida", ProductId = bAtolArroz1L.Id, Quantity = 2 });
            db.Combos.Add(c2);
            await db.SaveChangesAsync();
        }

        // 3.3 Estacional editable (placeholder)
        if (!await db.Combos.AnyAsync(c => c.Code == "ESTACIONAL"))
        {
            var c3 = new Combo
            {
                Code = "ESTACIONAL",
                Name = "Combo Estacional",
                Description = "Editable en producción",
                Price = 0m,
                IsSeasonal = true,
                Active = false
            };
            db.Combos.Add(c3);
            await db.SaveChangesAsync();
        }

        // ========= Venta demo (para KPIs / dashboard) =========
        if (!await db.Sales.AnyAsync())
        {
            var sale = new Sale
            {
                BranchId = branchCentral.Id,
                SoldAt   = DateTime.UtcNow, // SIEMPRE UTC
                Items    = new List<SaleItem>
                {
                    new SaleItem { Kind = "tamal",  RefId = tRojoCerdo.Id,     Name = tRojoCerdo.Name,     Quantity = 2, UnitPrice = 12m, LineTotal = 24m },
                    new SaleItem { Kind = "tamal",  RefId = tNegroPollo.Id,    Name = tNegroPollo.Name,    Quantity = 1, UnitPrice = 13m, LineTotal = 13m },
                    new SaleItem { Kind = "bebida", RefId = bAtolElote12.Id,   Name = bAtolElote12.Name,   Quantity = 2, UnitPrice = 10m, LineTotal = 20m },
                    new SaleItem { Kind = "bebida", RefId = bAtolArroz1L.Id,   Name = bAtolArroz1L.Name,   Quantity = 1, UnitPrice = 28m, LineTotal = 28m }
                }
            };

            sale.Subtotal = sale.Items.Sum(i => i.LineTotal);
            sale.Tax      = Math.Round(sale.Subtotal * 0.12m, 2);
            sale.Total    = sale.Subtotal + sale.Tax;

            // Descargar inventario
            var need = new Dictionary<Guid, decimal>
            {
                { invTamalUnidad.Id, sale.Items.Where(i => i.Kind == "tamal").Sum(i => (decimal)i.Quantity) },
                { invBebida12oz.Id,  sale.Items.Where(i => i.Kind == "bebida" && i.Name.Contains("12oz")).Sum(i => (decimal)i.Quantity) },
                { invBebida1L.Id,    sale.Items.Where(i => i.Kind == "bebida" && i.Name.Contains("1L")).Sum(i => (decimal)i.Quantity) }
            };

            foreach (var (invId, qty) in need)
            {
                if (qty <= 0) continue;
                var inv = await db.InventoryItems.FindAsync(invId);
                if (inv is null) continue;

                inv.Stock = Math.Max(0, inv.Stock - qty);
                db.StockMovements.Add(new StockMovement
                {
                    InventoryItemId = inv.Id,
                    Type = MovimientoTipo.Salida,
                    Quantity = qty,
                    UnitCost = inv.AvgCost,
                    Reason = "Venta (seed)",
                    BranchId = branchCentral.Id
                });
            }

            db.Sales.Add(sale);
            await db.SaveChangesAsync();
        }
    }
}
