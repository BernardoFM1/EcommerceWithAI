using Ecommerce.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Api.Orders;

public sealed class OrderService(EcommerceDbContext db)
{
    public async Task<CreateOrderResult> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // A single conditional UPDATE arbitrates concurrent buyers in PostgreSQL.
        // The loser observes zero affected rows after the winner claims the stock.
        var affected = await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE products SET stock = stock - {request.Quantity} WHERE id = {request.ProductId} AND stock >= {request.Quantity}",
            cancellationToken);

        if (affected == 0)
        {
            var exists = await db.Products.AnyAsync(product => product.Id == request.ProductId, cancellationToken);
            await transaction.RollbackAsync(cancellationToken);
            return exists ? new CreateOrderResult.InsufficientStock() : new CreateOrderResult.ProductNotFound();
        }

        var product = await db.Products.AsNoTracking()
            .SingleAsync(product => product.Id == request.ProductId, cancellationToken);
        var order = new Order
        {
            CreatedAt = DateTimeOffset.UtcNow,
            Total = product.Price * request.Quantity,
            Items = [new OrderItem
            {
                ProductId = product.Id,
                Quantity = request.Quantity,
                UnitPrice = product.Price
            }]
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new CreateOrderResult.Created(new OrderResponse(
            order.Id, order.CreatedAt, order.Total,
            order.Items.Select(item => new OrderItemResponse(item.ProductId, item.Quantity, item.UnitPrice)).ToArray()));
    }
}

public sealed record CreateOrderRequest(int ProductId, int Quantity);
public sealed record ProductResponse(int Id, string Name, decimal Price, int Stock);
public sealed record OrderResponse(int Id, DateTimeOffset CreatedAt, decimal Total, IReadOnlyList<OrderItemResponse> Items);
public sealed record OrderItemResponse(int ProductId, int Quantity, decimal UnitPrice);

public abstract record CreateOrderResult
{
    public sealed record Created(OrderResponse Order) : CreateOrderResult;
    public sealed record ProductNotFound : CreateOrderResult;
    public sealed record InsufficientStock : CreateOrderResult;
}

public sealed class Order
{
    public int Id { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public decimal Total { get; set; }
    public List<OrderItem> Items { get; set; } = [];
}

public sealed class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
