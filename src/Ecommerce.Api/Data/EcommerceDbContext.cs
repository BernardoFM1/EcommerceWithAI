using Ecommerce.Api.Orders;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Api.Data;

public sealed class EcommerceDbContext(DbContextOptions<EcommerceDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("products");
            entity.HasKey(product => product.Id);
            entity.Property(product => product.Id).HasColumnName("id");
            entity.Property(product => product.Name).HasColumnName("name").HasMaxLength(160).IsRequired();
            entity.Property(product => product.Price).HasColumnName("price").HasPrecision(12, 2);
            entity.Property(product => product.Stock).HasColumnName("stock");
            entity.ToTable(table => table.HasCheckConstraint("ck_products_stock_nonnegative", "stock >= 0"));
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(order => order.Id);
            entity.Property(order => order.Id).HasColumnName("id");
            entity.Property(order => order.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(order => order.Total).HasColumnName("total").HasPrecision(12, 2);
            entity.HasMany(order => order.Items).WithOne().HasForeignKey(item => item.OrderId);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("order_items");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id");
            entity.Property(item => item.OrderId).HasColumnName("order_id");
            entity.Property(item => item.ProductId).HasColumnName("product_id");
            entity.Property(item => item.Quantity).HasColumnName("quantity");
            entity.Property(item => item.UnitPrice).HasColumnName("unit_price").HasPrecision(12, 2);
            entity.HasOne<Product>().WithMany().HasForeignKey(item => item.ProductId);
        });
    }
}

public sealed class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
}
