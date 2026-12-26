using LibraryManagement.Api.Models;

namespace LibraryManagement.Api.Data;

/// <summary>Dữ liệu mẫu, chỉ nạp ở môi trường Development khi database còn trống.</summary>
public static class SampleData
{
    public static IReadOnlyList<Category> Create()
    {
        var literature = new Category { Name = "Văn học" };
        var science = new Category { Name = "Khoa học" };
        var technology = new Category { Name = "Công nghệ thông tin" };

        Add(literature, "Dế Mèn phiêu lưu ký", "Tô Hoài", 65_000m, 12);
        Add(literature, "Số đỏ", "Vũ Trọng Phụng", 78_000m, 8);
        Add(literature, "Nhà giả kim", "Paulo Coelho", 89_000m, 20);
        Add(science, "Lược sử thời gian", "Stephen Hawking", 145_000m, 5);
        Add(science, "Sapiens: Lược sử loài người", "Yuval Noah Harari", 219_000m, 7);
        Add(technology, "Clean Code", "Robert C. Martin", 395_000m, 4);
        Add(technology, "The Pragmatic Programmer", "David Thomas, Andrew Hunt", 420_000m, 0);

        return [literature, science, technology];
    }

    private static void Add(Category category, string title, string author, decimal price, int quantity) =>
        category.Books.Add(new Book { Title = title, Author = author, Price = price, Quantity = quantity });
}
