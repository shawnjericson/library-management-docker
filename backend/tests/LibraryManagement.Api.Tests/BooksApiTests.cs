using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using LibraryManagement.Api.Contracts;

namespace LibraryManagement.Api.Tests;

/// <summary>Bài 2: thêm, xem, sửa, xóa sách và các ràng buộc.</summary>
public sealed class BooksApiTests : IAsyncLifetime, IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;
    private CategoryResponse _literature = null!;
    private CategoryResponse _science = null!;

    public BooksApiTests() => _client = _factory.CreateClient();

    public async Task InitializeAsync()
    {
        _literature = await _client.CreateCategoryAsync("Văn học");
        _science = await _client.CreateCategoryAsync("Khoa học");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Crud_FullLifecycle()
    {
        // Thêm
        using HttpResponseMessage created = await _client.PostAsJsonAsync("/api/books", ApiClient.NewBook(_literature.Id));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        BookResponse book = await created.ReadAsync<BookResponse>();
        Assert.Equal(("Dế Mèn phiêu lưu ký", "Tô Hoài", 65_000m, 12, _literature.Id, "Văn học"),
            (book.Title, book.Author, book.Price, book.Quantity, book.CategoryId, book.CategoryName));
        Assert.Equal($"/api/books/{book.Id}", created.Headers.Location?.AbsolutePath);

        // Xem
        Assert.Equal(book, await _client.GetFromJsonAsync<BookResponse>($"/api/books/{book.Id}"));
        Assert.Equal([book], await _client.GetBooksAsync());

        // Sửa: đổi giá, số lượng và chuyển thể loại
        BookRequest change = ApiClient.NewBook(_science.Id, price: 70_000m, quantity: 0);
        using HttpResponseMessage updated = await _client.PutAsJsonAsync($"/api/books/{book.Id}", change);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        BookResponse afterUpdate = await updated.ReadAsync<BookResponse>();
        Assert.Equal((70_000m, 0, _science.Id, "Khoa học"),
            (afterUpdate.Price, afterUpdate.Quantity, afterUpdate.CategoryId, afterUpdate.CategoryName));
        Assert.Equal(afterUpdate, await _client.GetFromJsonAsync<BookResponse>($"/api/books/{book.Id}"));

        // Xóa
        using HttpResponseMessage deleted = await _client.DeleteAsync($"/api/books/{book.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        using HttpResponseMessage afterDelete = await _client.GetAsync($"/api/books/{book.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
        Assert.Empty(await _client.GetBooksAsync());
    }

    [Fact]
    public async Task Create_TrimsTitleAndAuthor()
    {
        BookResponse book = await _client.CreateBookAsync(
            ApiClient.NewBook(_literature.Id, title: "  Số đỏ ", author: " Vũ Trọng Phụng  "));

        Assert.Equal(("Số đỏ", "Vũ Trọng Phụng"), (book.Title, book.Author));
    }

    [Theory]
    [InlineData("Title", "", "Tô Hoài", 65000, 1, "Tên sách không được để trống.")]
    [InlineData("Title", "   ", "Tô Hoài", 65000, 1, "Tên sách không được để trống.")]
    [InlineData("Author", "Dế Mèn", "", 65000, 1, "Tác giả không được để trống.")]
    [InlineData("Price", "Dế Mèn", "Tô Hoài", 0, 1, "Giá phải lớn hơn 0 và không vượt quá 1.000.000.000.")]
    [InlineData("Price", "Dế Mèn", "Tô Hoài", -5000, 1, "Giá phải lớn hơn 0 và không vượt quá 1.000.000.000.")]
    [InlineData("Quantity", "Dế Mèn", "Tô Hoài", 65000, -1, "Số lượng không được âm.")]
    public async Task Create_InvalidField_Returns400(string field, string title, string author, int price, int quantity, string message)
    {
        BookRequest request = ApiClient.NewBook(_literature.Id, title, author, price, quantity);

        using HttpResponseMessage response = await _client.PostAsJsonAsync("/api/books", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, (await response.ReadProblemAsync()).ErrorsFor(field));
        Assert.Empty(await _client.GetBooksAsync());
    }

    [Fact]
    public async Task Create_ZeroQuantity_IsAllowed()
    {
        BookResponse book = await _client.CreateBookAsync(ApiClient.NewBook(_literature.Id, quantity: 0));

        Assert.Equal(0, book.Quantity);
    }

    [Fact]
    public async Task Create_UnknownCategory_Returns400OnCategoryId()
    {
        using HttpResponseMessage response = await _client.PostAsJsonAsync("/api/books", ApiClient.NewBook(categoryId: 999));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        JsonElement problem = await response.ReadProblemAsync();
        Assert.Equal(["Thể loại Id = 999 không tồn tại."], problem.ErrorsFor("CategoryId"));
        Assert.True(problem.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Create_MalformedJson_Returns400()
    {
        using var content = new StringContent("{\"title\": \"Dế Mèn\", \"price\": }", Encoding.UTF8, "application/json");

        using HttpResponseMessage response = await _client.PostAsync("/api/books", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_InvalidData_Returns400_AndKeepsBook()
    {
        BookResponse book = await _client.CreateBookAsync(ApiClient.NewBook(_literature.Id));

        using HttpResponseMessage response = await _client.PutAsJsonAsync(
            $"/api/books/{book.Id}", ApiClient.NewBook(_literature.Id, price: 0));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(book, await _client.GetFromJsonAsync<BookResponse>($"/api/books/{book.Id}"));
    }

    [Fact]
    public async Task Update_UnknownCategory_Returns400()
    {
        BookResponse book = await _client.CreateBookAsync(ApiClient.NewBook(_literature.Id));

        using HttpResponseMessage response = await _client.PutAsJsonAsync($"/api/books/{book.Id}", ApiClient.NewBook(categoryId: 999));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Thể loại Id = 999 không tồn tại.", (await response.ReadProblemAsync()).ErrorsFor("CategoryId"));
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task UnknownBook_Returns404Problem(string method)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), "/api/books/999");
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(ApiClient.NewBook(_literature.Id));
        }

        using HttpResponseMessage response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Sách Id = 999 không tồn tại.", (await response.ReadProblemAsync()).GetProperty("detail").GetString());
    }
}
