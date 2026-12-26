namespace LibraryManagement.Api.Models;

/// <summary>Thể loại sách. Một thể loại có nhiều sách.</summary>
public class Category
{
    public const int NameMaxLength = 100;

    public int Id { get; set; }

    public required string Name { get; set; }

    public ICollection<Book> Books { get; } = new List<Book>();
}
