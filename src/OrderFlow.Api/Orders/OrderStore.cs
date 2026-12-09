using System.Collections.Concurrent;

namespace OrderFlow.Api.Orders;

public interface IOrderStore
{
    void Add(Order order);
    Order? Find(Guid id);
}

// Singleton, so it MUST be thread-safe: many requests hit it at once.
public sealed class InMemoryOrderStore : IOrderStore
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();
    public void Add(Order order) => _orders[order.Id] = order;
    public Order? Find(Guid id) => _orders.GetValueOrDefault(id);
}