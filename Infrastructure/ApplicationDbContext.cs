using Microsoft.EntityFrameworkCore;
using CazuelaChapina.Api.Domain;

namespace CazuelaChapina.Api.Infrastructure;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Branch> Branches => Set<Branch>();

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Tamal> Tamales => Set<Tamal>();
    public DbSet<Bebida> Bebidas => Set<Bebida>();

    public DbSet<Combo> Combos => Set<Combo>();
    public DbSet<ComboItem> ComboItems => Set<ComboItem>();

    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
public DbSet<ProductInventoryLink> ProductInventoryLinks => Set<ProductInventoryLink>();

    protected override void OnModelCreating(ModelBuilder b)
{
    base.OnModelCreating(b);

    b.Entity<Product>().HasDiscriminator<string>("Discriminator")
        .HasValue<Tamal>("tamal")
        .HasValue<Bebida>("bebida");

    b.Entity<Combo>()
        .HasMany(c => c.Items)
        .WithOne(i => i.Combo)
        .HasForeignKey(i => i.ComboId);

    b.Entity<InventoryItem>()
        .HasIndex(x => x.Sku)
        .IsUnique();

    b.Entity<User>()
        .HasIndex(u => u.Email)
        .IsUnique();

    // Clave compuesta lógica (product + inventory) opcional con unique index
    b.Entity<ProductInventoryLink>()
        .HasIndex(x => new { x.ProductId, x.InventoryItemId })
        .IsUnique();

    b.Entity<Branch>().HasData(new Branch { Id = Guid.Parse("00000000-0000-0000-0000-000000000001"), Name = "Central" });
}
}
