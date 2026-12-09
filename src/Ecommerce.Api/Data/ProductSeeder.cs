using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Api.Data;

public static class ProductSeeder
{
    public static async Task SeedAsync(EcommerceDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        db.Products.AddRange(
            new Product { Name = "Fone Bluetooth", Price = 149.90m, Stock = 10 },
            new Product { Name = "Carregador USB-C", Price = 79.90m, Stock = 5 },
            new Product { Name = "Capa para celular", Price = 39.90m, Stock = 20 });

        await db.SaveChangesAsync(cancellationToken);
    }
}
