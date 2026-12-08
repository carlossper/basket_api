using BasketApi.Exceptions;
using BasketApi.Models;
using BasketApi.Services.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IntegrationTests;

public class ControllerTestsBase
{
    protected WebApplicationFactory<Program> WebAppFactory { get; private set; } = null!;
    protected HttpClient Client { get; private set; } = null!;

    [TestInitialize]
    public void TestInitialize()
    {
        WebAppFactory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => {
                services.RemoveAll<IProductService>();
                services.AddSingleton<IProductService, FixtureCatalog>();
            }));
        Client = WebAppFactory.CreateClient();
    }

    [TestCleanup]
    public void TestCleanup() { Client.Dispose(); WebAppFactory.Dispose(); }
}

public class FixtureCatalog : IProductService
{
    private static readonly ProductModel Product = new() { Id = 1, Name = "Fixture", Price = 12.50m, Size = "M", Stars = 4 };
    public Task<ProductModel> GetProductById(int id) => id == 1 ? Task.FromResult(Product) : throw new NotFoundException("Product not found.");
    public Task<IEnumerable<ProductModel>> GetHighestRankedProducts() => Task.FromResult<IEnumerable<ProductModel>>(new[] { Product });
    public Task<IEnumerable<ProductModel>> GetPaginatedProductsSortedByPrice(int page, int pageSize) => GetHighestRankedProducts();
    public Task<IEnumerable<ProductModel>> GetCheapestProducts(int count) => GetHighestRankedProducts();
}
