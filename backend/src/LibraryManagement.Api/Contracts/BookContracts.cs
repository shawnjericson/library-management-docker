using System.ComponentModel.DataAnnotations;
using LibraryManagement.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.Contracts;

/// <summary>Dữ liệu để thêm hoặc cập nhật sách.</summary>
public sealed record BookRequest
{
    public const string MaxPriceText = "1000000000";

    /// <summary>Tên sách.</summary>
    /// <example>Tuổi trẻ đáng giá bao nhiêu</example>
    [Required(ErrorMessage = "Tên sách không được để trống.")]
    [StringLength(Book.TitleMaxLength, ErrorMessage = "Tên sách tối đa {1} ký tự.")]
    public string Title { get; init; } = string.Empty;

    /// <summary>Tác giả.</summary>
    /// <example>Rosie Nguyễn</example>
    [Required(ErrorMessage = "Tác giả không được để trống.")]
    [StringLength(Book.AuthorMaxLength, ErrorMessage = "Tác giả tối đa {1} ký tự.")]
    public string Author { get; init; } = string.Empty;

    /// <summary>Giá bán (VND), lớn hơn 0.</summary>
    /// <example>90000</example>
    [Range(typeof(decimal), "0", MaxPriceText, MinimumIsExclusive = true, ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Giá phải lớn hơn 0 và không vượt quá 1.000.000.000.")]
    public decimal Price { get; init; }

    /// <summary>Số lượng trong kho, không âm.</summary>
    /// <example>10</example>
    [Range(0, int.MaxValue, ErrorMessage = "Số lượng không được âm.")]
    public int Quantity { get; init; }

    /// <summary>Mã thể loại. Thể loại phải tồn tại.</summary>
    /// <example>1</example>
    [Range(1, int.MaxValue, ErrorMessage = "Mã thể loại phải lớn hơn 0.")]
    public int CategoryId { get; init; }
}

/// <summary>Sách trả về từ API, kèm tên thể loại.</summary>
public sealed record BookResponse
{
    /// <summary>Mã sách.</summary>
    /// <example>1</example>
    public required int Id { get; init; }

    /// <summary>Tên sách.</summary>
    /// <example>Dế Mèn phiêu lưu ký</example>
    public required string Title { get; init; }

    /// <summary>Tác giả.</summary>
    /// <example>Tô Hoài</example>
    public required string Author { get; init; }

    /// <summary>Giá bán (VND).</summary>
    /// <example>65000</example>
    public required decimal Price { get; init; }

    /// <summary>Số lượng trong kho.</summary>
    /// <example>12</example>
    public required int Quantity { get; init; }

    /// <summary>Mã thể loại.</summary>
    /// <example>1</example>
    public required int CategoryId { get; init; }

    /// <summary>Tên thể loại.</summary>
    /// <example>Văn học</example>
    public required string CategoryName { get; init; }
}

/// <summary>
/// Điều kiện tìm kiếm và lọc sách. Mọi điều kiện đều không bắt buộc và kết hợp được với nhau (AND).
/// </summary>
public sealed record BookQuery : IValidatableObject
{
    public const int KeywordMaxLength = 200;

    /// <summary>Từ khóa, tìm trong tên sách hoặc tác giả (không phân biệt hoa thường).</summary>
    /// <example>Hawking</example>
    [FromQuery(Name = "keyword")]
    [StringLength(KeywordMaxLength, ErrorMessage = "Từ khóa tối đa {1} ký tự.")]
    public string? Keyword { get; init; }

    /// <summary>Chỉ lấy sách thuộc thể loại này.</summary>
    [FromQuery(Name = "categoryId")]
    [Range(1, int.MaxValue, ErrorMessage = "Mã thể loại phải lớn hơn 0.")]
    public int? CategoryId { get; init; }

    /// <summary>Giá thấp nhất (VND, tính cả giá trị này).</summary>
    [FromQuery(Name = "minPrice")]
    [Range(typeof(decimal), "0", BookRequest.MaxPriceText, ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Giá thấp nhất phải từ 0 đến 1.000.000.000.")]
    public decimal? MinPrice { get; init; }

    /// <summary>Giá cao nhất (VND, tính cả giá trị này).</summary>
    [FromQuery(Name = "maxPrice")]
    [Range(typeof(decimal), "0", BookRequest.MaxPriceText, ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Giá cao nhất phải từ 0 đến 1.000.000.000.")]
    public decimal? MaxPrice { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Dùng đúng tên tham số query để client biết tham số nào sai
        if (MinPrice > MaxPrice)
        {
            yield return new ValidationResult(
                "Giá thấp nhất phải nhỏ hơn hoặc bằng giá cao nhất.",
                ["minPrice", "maxPrice"]);
        }
    }
}
