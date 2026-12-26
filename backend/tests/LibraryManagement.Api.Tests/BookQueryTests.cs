using System.Net;
using LibraryManagement.Api.Contracts;

namespace LibraryManagement.Api.Tests;

/// <summary>Bài 3: tìm kiếm theo tên hoặc tác giả, lọc theo thể loại, lọc theo khoảng giá, kèm tên thể loại.</summary>
public sealed class BookQueryTests : IAsyncLifetime, IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;
    private CategoryResponse _literature = null!;
    private CategoryResponse _science = null!;

    public BookQueryTests() => _client = _factory.CreateClient();

    public async Task InitializeAsync()
    {
        _literature = await _client.CreateCategoryAsync("Văn học");
        _science = await _client.CreateCategoryAsync("Khoa học");

        await _client.CreateBookAsync(ApiClient.NewBook(_literature.Id, "Dế Mèn phiêu lưu ký", "Tô Hoài", 65_000m));
        await _client.CreateBookAsync(ApiClient.NewBook(_literature.Id, "Số đỏ", "Vũ Trọng Phụng", 78_000m));
        await _client.CreateBookAsync(ApiClient.NewBook(_literature.Id, "Nhà giả kim", "Paulo Coelho", 89_000m));
        await _client.CreateBookAsync(ApiClient.NewBook(_science.Id, "Lược sử thời gian", "Stephen Hawking", 145_000m));
        await _client.CreateBookAsync(ApiClient.NewBook(_science.Id, "Sapiens: Lược sử loài người", "Yuval Noah Harari", 219_000m));
        await _client.CreateBookAsync(ApiClient.NewBook(_science.Id, "100% sự thật", "Tác giả_ẩn danh", 50_000m));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private async Task<string[]> TitlesAsync(string queryString) =>
        (await _client.GetBooksAsync(queryString)).Select(book => book.Title).ToArray();

    [Fact]
    public async Task NoFilter_ReturnsAllBooks_WithCategoryName()
    {
        BookResponse[] books = await _client.GetBooksAsync();

        Assert.Equal(6, books.Length);
        Assert.All(books, book => Assert.Equal(book.CategoryId == _literature.Id ? "Văn học" : "Khoa học", book.CategoryName));
    }

    [Fact]
    public async Task Keyword_MatchesTitle()
    {
        Assert.Equal(["Lược sử thời gian", "Sapiens: Lược sử loài người"], await TitlesAsync("?keyword=lược sử"));
    }

    [Fact]
    public async Task Keyword_MatchesAuthor_CaseInsensitive()
    {
        Assert.Equal(["Lược sử thời gian"], await TitlesAsync("?keyword=HAWKING"));
    }

    [Fact]
    public async Task Keyword_MatchesTitleOrAuthor()
    {
        // "ki" khớp tên sách "Nhà giả kim" và tác giả "Stephen Hawking" của một sách khác
        Assert.Equal(["Nhà giả kim", "Lược sử thời gian"], await TitlesAsync("?keyword=ki"));
    }

    [Theory]
    [InlineData("%")]
    [InlineData("_")]
    public async Task Keyword_TreatsWildcardsLiterally(string wildcard)
    {
        string[] titles = await TitlesAsync("?keyword=" + Uri.EscapeDataString(wildcard));

        Assert.Equal(["100% sự thật"], titles);
    }

    [Fact]
    public async Task Keyword_NoMatch_ReturnsEmptyList()
    {
        Assert.Empty(await TitlesAsync("?keyword=không-có-sách-này"));
    }

    [Fact]
    public async Task CategoryFilter_ReturnsOnlyThatCategory()
    {
        BookResponse[] books = await _client.GetBooksAsync($"?categoryId={_literature.Id}");

        Assert.Equal(["Dế Mèn phiêu lưu ký", "Số đỏ", "Nhà giả kim"], books.Select(book => book.Title));
        Assert.All(books, book => Assert.Equal("Văn học", book.CategoryName));
    }

    [Fact]
    public async Task CategoryFilter_UnknownCategory_ReturnsEmptyList()
    {
        Assert.Empty(await TitlesAsync("?categoryId=999"));
    }

    [Fact]
    public async Task PriceRange_IncludesBothBoundaries()
    {
        Assert.Equal(["Dế Mèn phiêu lưu ký", "Số đỏ", "Nhà giả kim"], await TitlesAsync("?minPrice=65000&maxPrice=89000"));
    }

    [Fact]
    public async Task PriceRange_OnlyMinOrOnlyMax()
    {
        Assert.Equal(["Sapiens: Lược sử loài người"], await TitlesAsync("?minPrice=200000"));
        Assert.Equal(["100% sự thật"], await TitlesAsync("?maxPrice=60000"));
    }

    [Fact]
    public async Task Filters_CanBeCombined()
    {
        Assert.Equal(["Lược sử thời gian"], await TitlesAsync($"?keyword=lược sử&categoryId={_science.Id}&maxPrice=150000"));
    }

    [Theory]
    [InlineData("?minPrice=200000&maxPrice=100000", "minPrice", "Giá thấp nhất phải nhỏ hơn hoặc bằng giá cao nhất.")]
    [InlineData("?minPrice=200000&maxPrice=100000", "maxPrice", "Giá thấp nhất phải nhỏ hơn hoặc bằng giá cao nhất.")]
    [InlineData("?minPrice=-1", "minPrice", "Giá thấp nhất phải từ 0 đến 1.000.000.000.")]
    [InlineData("?categoryId=0", "categoryId", "Mã thể loại phải lớn hơn 0.")]
    public async Task InvalidQuery_Returns400(string queryString, string field, string message)
    {
        using HttpResponseMessage response = await _client.GetAsync($"/api/books{queryString}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, (await response.ReadProblemAsync()).ErrorsFor(field));
    }

    [Fact]
    public async Task InvalidNumber_Returns400()
    {
        using HttpResponseMessage response = await _client.GetAsync("/api/books?minPrice=abc");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["Giá trị 'abc' không hợp lệ."], (await response.ReadProblemAsync()).ErrorsFor("minPrice"));
    }
}
