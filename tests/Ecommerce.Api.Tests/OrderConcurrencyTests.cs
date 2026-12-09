using Ecommerce.Api.Data;
using Ecommerce.Api.Orders;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Ecommerce.Api.Tests;

public sealed class OrderConcurrencyTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        await using var db = CreateDbContext();
        await db.Database.EnsureCreatedAsync();
        db.Products.Add(new Product { Name = "Última unidade", Price = 100m, Stock = 1 });
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync() => await _postgres.DisposeAsync();

    [Fact]
    public async Task Two_customers_competing_for_last_unit_create_only_one_order()
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = Enumerable.Range(0, 2).Select(async _ =>
        {
            await start.Task;
            await using var db = CreateDbContext();
            return await new OrderService(db).CreateAsync(new CreateOrderRequest(1, 1), CancellationToken.None);
        }).ToArray();

        start.SetResult();
        var results = await Task.WhenAll(attempts);

        Assert.Single(results.OfType<CreateOrderResult.Created>());
        Assert.Single(results.OfType<CreateOrderResult.InsufficientStock>());

        await using var verification = CreateDbContext();
        Assert.Equal(0, await verification.Products.Where(product => product.Id == 1)
            .Select(product => product.Stock).SingleAsync());
        Assert.Equal(1, await verification.Orders.CountAsync());
    }

    private EcommerceDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<EcommerceDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;
        return new EcommerceDbContext(options);
    }
}
