using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

/// <summary>
/// Інтеграційні тести (додаткове завдання 4): справжній конвеєр ASP.NET Core у пам'яті, без порту
/// і без мережі. Кожен тест отримує нову фабрику, отже й нове сховище-Singleton.
/// </summary>
public class ProductsApiTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory = new();
    private readonly HttpClient _client;

    public ProductsApiTests() => _client = _factory.CreateClient();

    private sealed record Product(string Sku, string Name, int Stock);

    private sealed record Problem(string? Title, int Status, Dictionary<string, string[]>? Errors);

    private static object Card(string sku = "SKU-100", string name = "Цемент М400", decimal price = 215.5m) =>
        new { sku, name, category = "будматеріали", unit = "мішок", price, minStock = 10 };

    [Fact]
    public async Task Post_Returns201_AndLocationLeadsToSameProduct()
    {
        HttpResponseMessage created = await _client.PostAsJsonAsync("/api/products", Card());

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("/api/products/SKU-100", created.Headers.Location!.OriginalString);
        Product? byLocation = await _client.GetFromJsonAsync<Product>(created.Headers.Location);
        Assert.Equal("Цемент М400", byLocation!.Name);
    }

    [Fact]
    public async Task Post_Invalid_Returns400_WithFieldErrors()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/products",
            new { sku = "", name = "X", category = "a", unit = "", price = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Problem? problem = await response.Content.ReadFromJsonAsync<Problem>();
        Assert.Equal(["Price", "Sku", "Unit"], problem!.Errors!.Keys.Order());
    }

    [Fact]
    public async Task Post_WrongJsonType_Returns400_Not500()
    {
        var content = new StringContent("{\"sku\":\"SKU-1\",\"price\":\"abc\"}", System.Text.Encoding.UTF8, "application/json");

        HttpResponseMessage response = await _client.PostAsync("/api/products", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Crud_Cycle_EndsWith404()
    {
        await _client.PostAsJsonAsync("/api/products", Card("SKU-200", "Пісок"));

        HttpResponseMessage put = await _client.PutAsJsonAsync("/api/products/SKU-200", Card("SKU-200", "Пісок кварцовий"));
        HttpResponseMessage delete = await _client.DeleteAsync("/api/products/SKU-200");
        HttpResponseMessage get = await _client.GetAsync("/api/products/SKU-200");

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal("application/problem+json", get.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task DomainRules_Return409()
    {
        await _client.PostAsJsonAsync("/api/products", Card());
        await _client.PostAsJsonAsync("/api/products/SKU-100/receipts", new { batchNo = "П-1", quantity = 40 });

        HttpResponseMessage duplicate = await _client.PostAsJsonAsync("/api/products", Card());
        HttpResponseMessage deleteWithStock = await _client.DeleteAsync("/api/products/SKU-100");

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, deleteWithStock.StatusCode);
        Problem? problem = await deleteWithStock.Content.ReadFromJsonAsync<Problem>();
        Assert.Equal(409, problem!.Status);
    }

    [Fact]
    public async Task Search_Paginates()
    {
        for (int i = 1; i <= 3; i++)
            await _client.PostAsJsonAsync("/api/products", Card($"SKU-30{i}", $"Цегла {i}"));

        var page = await _client.GetFromJsonAsync<Page>("/api/products/search?search=цегла&page=2&pageSize=2");

        Assert.Equal(3, page!.Total);
        Assert.Equal("SKU-303", Assert.Single(page.Items).Sku);
    }

    private sealed record Page(List<Product> Items, int Total);

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
