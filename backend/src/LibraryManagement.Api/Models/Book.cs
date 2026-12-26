namespace LibraryManagement.Api.Models;

/// <summary>Sách. Mỗi sách thuộc đúng một thể loại.</summary>
public class Book
{
    public const int TitleMaxLength = 200;
    public const int AuthorMaxLength = 150;

    public int Id { get; set; }

    public required string Title { get; set; }

    public required string Author { get; set; }

    public decimal Price { get; set; }

    public int Quantity { get; set; }

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;
}
