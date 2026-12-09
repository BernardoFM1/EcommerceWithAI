using Ecommerce.Api.Data;
using Ecommerce.Api.Orders;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Ecommerce")
    ?? "Host=localhost;Port=5432;Database=ecommerce;Username=app;Password=app";

builder.Services.AddDbContext<EcommerceDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<OrderService>();

var app = builder.Build();

// The first version creates its schema on startup. We will replace this with
// versioned EF migrations before adding schema changes that need safe rollout.
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EcommerceDbContext>();
    await db.Database.EnsureCreatedAsync();
    await ProductSeeder.SeedAsync(db);
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/products", async (EcommerceDbContext db, CancellationToken cancellationToken) =>
    Results.Ok(await db.Products.AsNoTracking()
        .OrderBy(product => product.Id)
        .Select(product => new ProductResponse(product.Id, product.Name, product.Price, product.Stock))
        .ToListAsync(cancellationToken)));

app.MapPost("/orders", async (CreateOrderRequest request, OrderService orders, CancellationToken cancellationToken) =>
{
    if (request.ProductId <= 0 || request.Quantity is < 1 or > 99)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["request"] = ["Informe um produto válido e uma quantidade entre 1 e 99."]
        });
    }

    var result = await orders.CreateAsync(request, cancellationToken);
    return result switch
    {
        CreateOrderResult.Created created => Results.Created($"/orders/{created.Order.Id}", created.Order),
        CreateOrderResult.ProductNotFound => Results.NotFound(new { message = "Produto não encontrado." }),
        CreateOrderResult.InsufficientStock => Results.Conflict(new { message = "Estoque insuficiente." }),
        _ => Results.StatusCode(StatusCodes.Status500InternalServerError)
    };
});

app.Run();

public partial class Program;
