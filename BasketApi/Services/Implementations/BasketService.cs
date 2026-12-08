using BasketApi.Exceptions;
using BasketApi.Models;
using BasketApi.Services.Contracts;
using System.Collections.Concurrent;

namespace BasketApi.Services.Implementations;

// Singleton in-memory store. Each basket is locked for mutations and copied on read.
public class BasketService(IProductService productService) : IBasketService
{
    private static readonly ConcurrentDictionary<Guid, BasketModel> Baskets = new();

    public Guid CreateBasket()
    {
        var basket = new BasketModel { Id = Guid.NewGuid() };
        Baskets[basket.Id] = basket;
        return basket.Id;
    }

    private static BasketModel Find(Guid id) => Baskets.TryGetValue(id, out var basket)
        ? basket : throw new NotFoundException($"Basket {id} not found.");

    private static OrderLineModel Copy(OrderLineModel line) => new() {
        ProductId = line.ProductId, ProductName = line.ProductName, ProductSize = line.ProductSize,
        ProductUnitPrice = line.ProductUnitPrice, Quantity = line.Quantity, TotalPrice = line.TotalPrice
    };
    private static BasketModel Snapshot(BasketModel basket) => new() { Id = basket.Id, OrderLines = basket.OrderLines.Select(Copy).ToList() };

    public BasketModel GetBasketById(Guid id)
    {
        var basket = Find(id);
        lock (basket) return Snapshot(basket);
    }

    public async Task<BasketModel> AddProductToBasket(Guid basketId, int productId, int quantity)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be positive.");
        var basket = Find(basketId);
        var product = await productService.GetProductById(productId) ?? throw new NotFoundException($"Product {productId} not found.");
        if (product.Price < 0) throw new BasketApiBaseException("Catalog returned a negative price.");
        lock (basket)
        {
            var line = basket.OrderLines.FirstOrDefault(x => x.ProductId == productId);
            if (line is null)
            {
                line = new OrderLineModel { ProductId = product.Id, ProductName = product.Name, ProductSize = product.Size, ProductUnitPrice = product.Price };
            }
            var newQuantity = checked(line.Quantity + quantity);
            var newTotal = checked(newQuantity * line.ProductUnitPrice!.Value);
            if (!basket.OrderLines.Contains(line)) basket.OrderLines.Add(line);
            line.Quantity = newQuantity;
            line.TotalPrice = newTotal;
            return Snapshot(basket);
        }
    }

    public void AddOrderLinesToBasket(Guid basketId, List<OrderLineModel> orderLines)
    {
        if (orderLines is null || orderLines.Any(x => x is null || x.Quantity <= 0 || x.ProductUnitPrice is null || x.ProductUnitPrice < 0))
            throw new ArgumentException("Each line requires a positive quantity and non-negative unit price.");
        var lines = orderLines.Select(Copy).ToList();
        foreach (var line in lines) line.TotalPrice = checked(line.Quantity * line.ProductUnitPrice!.Value);
        var basket = Find(basketId);
        lock (basket) basket.OrderLines.AddRange(lines);
    }
}
