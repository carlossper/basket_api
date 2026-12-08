using System.Net;
using System.Net.Http.Json;
using BasketApi.Models;

namespace IntegrationTests;

[TestClass]
public class ProductControllerTests : ControllerTestsBase
{
    [TestMethod]
    public async Task CatalogUsesFixtureAndMissingProductReturns404()
    {
        var product = await Client.GetFromJsonAsync<ProductModel>("/api/Product/1");
        Assert.AreEqual(12.50m, product!.Price);
        Assert.AreEqual(HttpStatusCode.NotFound, (await Client.GetAsync("/api/Product/999")).StatusCode);
    }

    [TestMethod]
    public async Task NegativeQuantityDoesNotChangeBasket()
    {
        var create = await Client.PostAsJsonAsync("/api/Basket/create", new OrderModel());
        var id = await create.Content.ReadFromJsonAsync<Guid>();
        Assert.AreEqual(HttpStatusCode.OK, (await Client.PostAsync($"/api/Basket/{id}/products/1?quantity=2", null)).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await Client.PostAsync($"/api/Basket/{id}/products/1?quantity=-3", null)).StatusCode);
        var basket = await Client.GetFromJsonAsync<BasketModel>($"/api/Basket/{id}");
        Assert.AreEqual(2, basket!.OrderLines.Single().Quantity);
        Assert.AreEqual(25m, basket.OrderLines.Single().TotalPrice);
        Assert.AreEqual(HttpStatusCode.NotFound, (await Client.PostAsync($"/api/Basket/{id}/products/999?quantity=1", null)).StatusCode);
    }

    [TestMethod]
    public async Task ConcurrentAddsAreNotLost()
    {
        var create = await Client.PostAsJsonAsync("/api/Basket/create", new OrderModel());
        var id = await create.Content.ReadFromJsonAsync<Guid>();
        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Client.PostAsync($"/api/Basket/{id}/products/1?quantity=1", null)));
        Assert.IsTrue(responses.All(r => r.IsSuccessStatusCode));
        var basket = await Client.GetFromJsonAsync<BasketModel>($"/api/Basket/{id}");
        Assert.AreEqual(20, basket!.OrderLines.Single().Quantity);
        Assert.AreEqual(250m, basket.OrderLines.Single().TotalPrice);
    }
}
