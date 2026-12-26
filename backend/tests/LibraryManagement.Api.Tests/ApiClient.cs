using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LibraryManagement.Api.Contracts;

namespace LibraryManagement.Api.Tests;

/// <summary>Các thao tác gọi API dùng chung cho nhiều test.</summary>
internal static class ApiClient
{
    public static async Task<CategoryResponse> CreateCategoryAsync(this HttpClient client, string name)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/categories", new CategoryRequest { Name = name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.ReadAsync<CategoryResponse>();
    }

    public static async Task<BookResponse> CreateBookAsync(this HttpClient client, BookRequest request)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/books", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.ReadAsync<BookResponse>();
    }

    public static BookRequest NewBook(int categoryId, string title = "Dế Mèn phiêu lưu ký", string author = "Tô Hoài",
        decimal price = 65_000m, int quantity = 12) => new()
    {
        Title = title,
        Author = author,
        Price = price,
        Quantity = quantity,
        CategoryId = categoryId,
    };

    public static async Task<BookResponse[]> GetBooksAsync(this HttpClient client, string queryString = "")
    {
        BookResponse[]? books = await client.GetFromJsonAsync<BookResponse[]>($"/api/books{queryString}");
        return books ?? [];
    }

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>()
        ?? throw new InvalidOperationException($"Response không có nội dung {typeof(T).Name}.");

    /// <summary>Đọc ProblemDetails dạng JSON thô để kiểm tra cả title, detail, errors và traceId.</summary>
    public static async Task<JsonElement> ReadProblemAsync(this HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }

    public static string[] ErrorsFor(this JsonElement problem, string field) =>
        problem.GetProperty("errors").GetProperty(field).EnumerateArray().Select(e => e.GetString() ?? string.Empty).ToArray();
}
