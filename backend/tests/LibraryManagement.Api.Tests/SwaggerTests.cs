using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LibraryManagement.Api.Contracts;

namespace LibraryManagement.Api.Tests;

/// <summary>Chạy ở môi trường Development như khi mở Swagger UI trên máy.</summary>
public sealed class SwaggerTests : IDisposable
{
    private readonly ApiFactory _factory = new("Development");
    private readonly HttpClient _client;

    public SwaggerTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private async Task<JsonElement> GetSwaggerDocumentAsync()
    {
        using JsonDocument document = JsonDocument.Parse(await _client.GetStringAsync("/swagger/v1/swagger.json"));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData("/api/categories", "get")]
    [InlineData("/api/categories", "post")]
    [InlineData("/api/categories/{id}", "get")]
    [InlineData("/api/books", "get")]
    [InlineData("/api/books", "post")]
    [InlineData("/api/books/{id}", "get")]
    [InlineData("/api/books/{id}", "put")]
    [InlineData("/api/books/{id}", "delete")]
    public async Task SwaggerDocument_ListsEveryEndpoint_WithSummary(string path, string method)
    {
        JsonElement root = await GetSwaggerDocumentAsync();

        JsonElement operation = root.GetProperty("paths").GetProperty(path).GetProperty(method);
        Assert.False(string.IsNullOrWhiteSpace(operation.GetProperty("summary").GetString()));
    }

    [Fact]
    public async Task SwaggerDocument_BookSearch_ExposesQueryParameters()
    {
        JsonElement root = await GetSwaggerDocumentAsync();

        string[] parameters = root.GetProperty("paths").GetProperty("/api/books").GetProperty("get")
            .GetProperty("parameters").EnumerateArray()
            .Select(parameter => parameter.GetProperty("name").GetString() ?? string.Empty)
            .ToArray();

        Assert.Equal(["keyword", "categoryId", "minPrice", "maxPrice"], parameters);
    }

    [Fact]
    public async Task SwaggerUi_IsServed()
    {
        using HttpResponseMessage response = await _client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Development_SeedsSampleData()
    {
        CategoryResponse[]? categories = await _client.GetFromJsonAsync<CategoryResponse[]>("/api/categories");
        BookResponse[]? books = await _client.GetFromJsonAsync<BookResponse[]>("/api/books");

        Assert.Equal(3, categories?.Length);
        Assert.Equal(7, books?.Length);
        Assert.Equal(7, categories?.Sum(category => category.BookCount));
    }
}
