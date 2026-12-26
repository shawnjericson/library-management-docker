using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LibraryManagement.Api.Contracts;

namespace LibraryManagement.Api.Tests;

public sealed class CategoriesApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public CategoriesApiTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task GetAll_EmptyDatabase_ReturnsEmptyList()
    {
        CategoryResponse[]? categories = await _client.GetFromJsonAsync<CategoryResponse[]>("/api/categories");

        Assert.NotNull(categories);
        Assert.Empty(categories);
    }

    [Fact]
    public async Task Create_ValidName_Returns201WithLocation()
    {
        using HttpResponseMessage response = await _client.PostAsJsonAsync(
            "/api/categories", new CategoryRequest { Name = "  Văn học  " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        CategoryResponse created = await response.ReadAsync<CategoryResponse>();
        Assert.Equal(("Văn học", 0), (created.Name, created.BookCount));
        Assert.Equal($"/api/categories/{created.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(created, await _client.GetFromJsonAsync<CategoryResponse>(response.Headers.Location));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_BlankName_Returns400(string name)
    {
        using HttpResponseMessage response = await _client.PostAsJsonAsync("/api/categories", new CategoryRequest { Name = name });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        JsonElement problem = await response.ReadProblemAsync();
        Assert.Equal("Dữ liệu không hợp lệ.", problem.GetProperty("title").GetString());
        Assert.Contains("Tên thể loại không được để trống.", problem.ErrorsFor("Name"));
    }

    [Fact]
    public async Task Create_DuplicateName_Returns409()
    {
        await _client.CreateCategoryAsync("Văn học");

        using HttpResponseMessage response = await _client.PostAsJsonAsync("/api/categories", new CategoryRequest { Name = "Văn học " });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        JsonElement problem = await response.ReadProblemAsync();
        Assert.Equal("Thể loại 'Văn học' đã tồn tại.", problem.GetProperty("detail").GetString());
        Assert.True(problem.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task GetAll_ReturnsCategoriesInOrder_WithBookCount()
    {
        CategoryResponse literature = await _client.CreateCategoryAsync("Văn học");
        CategoryResponse science = await _client.CreateCategoryAsync("Khoa học");
        await _client.CreateBookAsync(ApiClient.NewBook(literature.Id, title: "Số đỏ"));
        await _client.CreateBookAsync(ApiClient.NewBook(literature.Id, title: "Dế Mèn phiêu lưu ký"));

        CategoryResponse[]? categories = await _client.GetFromJsonAsync<CategoryResponse[]>("/api/categories");

        Assert.Equal(
            [(literature.Id, "Văn học", 2), (science.Id, "Khoa học", 0)],
            categories!.Select(c => (c.Id, c.Name, c.BookCount)));
    }

    [Fact]
    public async Task GetById_Unknown_Returns404Problem()
    {
        using HttpResponseMessage response = await _client.GetAsync("/api/categories/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Thể loại Id = 999 không tồn tại.", (await response.ReadProblemAsync()).GetProperty("detail").GetString());
    }
}
