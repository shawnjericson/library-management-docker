using System.Linq.Expressions;
using LibraryManagement.Api.Contracts;
using LibraryManagement.Api.Data;
using LibraryManagement.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Api.Services;

public sealed class CategoryService(AppDbContext db)
{
    // Số đầu sách được đếm bằng subquery COUNT trong SQL, không tải danh sách sách về
    private static readonly Expression<Func<Category, CategoryResponse>> ToResponse = category => new CategoryResponse
    {
        Id = category.Id,
        Name = category.Name,
        BookCount = category.Books.Count,
    };

    public async Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.Categories
            .AsNoTracking()
            .OrderBy(category => category.Id)
            .Select(ToResponse)
            .ToListAsync(cancellationToken);

    public Task<CategoryResponse?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        db.Categories
            .AsNoTracking()
            .Where(category => category.Id == id)
            .Select(ToResponse)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<CategoryResponse> CreateAsync(CategoryRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        string name = request.Name.Trim();
        if (await db.Categories.AnyAsync(category => category.Name == name, cancellationToken))
        {
            throw new ConflictException($"Thể loại '{name}' đã tồn tại.");
        }

        var category = new Category { Name = name };
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);

        return new CategoryResponse { Id = category.Id, Name = category.Name, BookCount = 0 };
    }
}
