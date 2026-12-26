using LibraryManagement.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagement.Api.Data.Configurations;

public sealed class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        // Ràng buộc của đề được giữ cả ở mức database: giá > 0, số lượng không âm
        builder.ToTable("Books", table =>
        {
            table.HasCheckConstraint("CK_Books_Price_Positive", "[Price] > 0");
            table.HasCheckConstraint("CK_Books_Quantity_NonNegative", "[Quantity] >= 0");
        });

        builder.Property(book => book.Title)
            .IsRequired()
            .HasMaxLength(Book.TitleMaxLength);

        builder.Property(book => book.Author)
            .IsRequired()
            .HasMaxLength(Book.AuthorMaxLength);

        // Tiền: decimal(18,2), không dùng float/double để tránh sai số làm tròn
        builder.Property(book => book.Price).HasPrecision(18, 2);

        // Phục vụ lọc theo khoảng giá
        builder.HasIndex(book => book.Price);

        // Category 1 - n Book. Restrict: không xóa dây chuyền sách khi xóa thể loại
        builder.HasOne(book => book.Category)
            .WithMany(category => category.Books)
            .HasForeignKey(book => book.CategoryId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
