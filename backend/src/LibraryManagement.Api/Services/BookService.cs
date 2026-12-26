using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using LibraryManagement.Api.Contracts;
using LibraryManagement.Api.Data;
using LibraryManagement.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Api.Services;

public sealed class BookService(AppDbContext db)
{
    private const string LikeEscape = "\\";

    // Projection: chỉ lấy đúng các cột cần trả về, tên thể loại lấy bằng JOIN trong SQL
    private static readonly Expression<Func<Book, BookResponse>> ToResponse = book => new BookResponse
    {
        Id = book.Id,
        Title = book.Title,
        Author = book.Author,
        Price = book.Price,
        Quantity = book.Quantity,
        CategoryId = book.CategoryId,
        CategoryName = book.Category.Name,
    };

    /// <summary>
    /// Danh sách sách kèm tên thể loại, lọc theo các điều kiện có trong <paramref name="query"/>.
    /// Toàn bộ điều kiện được EF Core dịch thành một câu SELECT ... WHERE chạy trên SQL Server.
    /// </summary>
    public async Task<IReadOnlyList<BookResponse>> SearchAsync(BookQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<Book> books = db.Books.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            // Escape %, _ và [ để từ khóa được so khớp đúng nghĩa đen
            string pattern = $"%{EscapeLike(query.Keyword.Trim())}%";
            books = books.Where(book =>
                EF.Functions.Like(book.Title, pattern, LikeEscape) ||
                EF.Functions.Like(book.Author, pattern, LikeEscape));
        }

        if (query.CategoryId is int categoryId)
        {
            books = books.Where(book => book.CategoryId == categoryId);
        }

        if (query.MinPrice is decimal minPrice)
        {
            books = books.Where(book => book.Price >= minPrice);
        }

        if (query.MaxPrice is decimal maxPrice)
        {
            books = books.Where(book => book.Price <= maxPrice);
        }

        return await books
            .OrderBy(book => book.Id)
            .Select(ToResponse)
            .ToListAsync(cancellationToken);
    }

    public Task<BookResponse?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        db.Books
            .AsNoTracking()
            .Where(book => book.Id == id)
            .Select(ToResponse)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<BookResponse> CreateAsync(BookRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        var book = new Book { Title = request.Title.Trim(), Author = request.Author.Trim() };
        Apply(book, request);

        db.Books.Add(book);
        await db.SaveChangesAsync(cancellationToken);

        return await GetRequiredAsync(book.Id, cancellationToken);
    }

    /// <returns>Sách sau khi cập nhật, hoặc <c>null</c> nếu không tồn tại.</returns>
    public async Task<BookResponse?> UpdateAsync(int id, BookRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Book? book = await db.Books.FindAsync([id], cancellationToken);
        if (book is null)
        {
            return null;
        }

        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        Apply(book, request);
        await db.SaveChangesAsync(cancellationToken);

        return await GetRequiredAsync(id, cancellationToken);
    }

    /// <returns><c>true</c> nếu đã xóa, <c>false</c> nếu sách không tồn tại.</returns>
    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
        await db.Books.Where(book => book.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    internal static string EscapeLike(string value) =>
        value.Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
             .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
             .Replace("_", LikeEscape + "_", StringComparison.Ordinal)
             .Replace("[", LikeEscape + "[", StringComparison.Ordinal);

    private static void Apply(Book book, BookRequest request)
    {
        book.Title = request.Title.Trim();
        book.Author = request.Author.Trim();
        book.Price = request.Price;
        book.Quantity = request.Quantity;
        book.CategoryId = request.CategoryId;
    }

    /// <summary>Ràng buộc "thể loại phải tồn tại": trả về 400 và chỉ rõ field CategoryId.</summary>
    private async Task EnsureCategoryExistsAsync(int categoryId, CancellationToken cancellationToken)
    {
        if (!await db.Categories.AnyAsync(category => category.Id == categoryId, cancellationToken))
        {
            throw new ValidationException(
                new ValidationResult($"Thể loại Id = {categoryId} không tồn tại.", [nameof(BookRequest.CategoryId)]),
                validatingAttribute: null,
                value: categoryId);
        }
    }

    private async Task<BookResponse> GetRequiredAsync(int id, CancellationToken cancellationToken) =>
        await GetByIdAsync(id, cancellationToken)
        ?? throw new InvalidOperationException($"Không đọc lại được sách Id = {id} vừa lưu.");
}
