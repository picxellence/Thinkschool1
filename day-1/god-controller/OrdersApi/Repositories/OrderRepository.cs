// Repositories/OrderRepository.cs
using Microsoft.EntityFrameworkCore;

public interface IOrderRepository
{
    Task<Customer?> GetCustomerAsync(int id, CancellationToken ct);
    Task<int> CountPendingAsync(int customerId, CancellationToken ct);
    Task AddAsync(Order order, CancellationToken ct);
}

public sealed class OrderRepository(OrderDbContext db, ILogger<OrderRepository> logger) : IOrderRepository
{
    public Task<Customer?> GetCustomerAsync(int id, CancellationToken ct) =>
        db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<int> CountPendingAsync(int customerId, CancellationToken ct) =>
        db.Orders.CountAsync(o => o.CustomerId == customerId && o.Status == OrderStatus.Pending, ct);

    public async Task AddAsync(Order order, CancellationToken ct)
    {
        db.Orders.Add(order);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Failed to save order for customer {CustomerId}", order.CustomerId);
            throw;
        }
    }
}