using System.ComponentModel.DataAnnotations;
using LibraryManagement.Api.Models;

namespace LibraryManagement.Api.Contracts;

/// <summary>Dữ liệu để thêm thể loại.</summary>
public sealed record CategoryRequest
{
    /// <summary>Tên thể loại, không trùng với thể loại đã có.</summary>
    /// <example>Kinh tế</example>
    [Required(ErrorMessage = "Tên thể loại không được để trống.")]
    [StringLength(Category.NameMaxLength, ErrorMessage = "Tên thể loại tối đa {1} ký tự.")]
    public string Name { get; init; } = string.Empty;
}

/// <summary>Thể loại trả về từ API.</summary>
public sealed record CategoryResponse
{
    /// <summary>Mã thể loại.</summary>
    /// <example>1</example>
    public required int Id { get; init; }

    /// <summary>Tên thể loại.</summary>
    /// <example>Văn học</example>
    public required string Name { get; init; }

    /// <summary>Số đầu sách thuộc thể loại.</summary>
    /// <example>3</example>
    public required int BookCount { get; init; }
}
