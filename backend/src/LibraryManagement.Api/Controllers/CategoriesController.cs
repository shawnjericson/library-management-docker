using System.Net.Mime;
using LibraryManagement.Api.Contracts;
using LibraryManagement.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.Controllers;

/// <summary>Quản lý thể loại sách.</summary>
[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(CategoryService categories) : ControllerBase
{
    /// <summary>Hiển thị danh sách thể loại.</summary>
    /// <response code="200">Danh sách thể loại, kèm số đầu sách của từng thể loại.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CategoryResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<IReadOnlyList<CategoryResponse>> GetAll(CancellationToken cancellationToken) =>
        await categories.GetAllAsync(cancellationToken);

    /// <summary>Lấy thể loại theo Id.</summary>
    /// <param name="id">Mã thể loại.</param>
    /// <param name="cancellationToken">Hủy khi client ngắt kết nối.</param>
    /// <response code="200">Thể loại tìm được.</response>
    /// <response code="404">Không có thể loại với Id này.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<CategoryResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        CategoryResponse? category = await categories.GetByIdAsync(id, cancellationToken);
        return category is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Không tìm thấy.", detail: $"Thể loại Id = {id} không tồn tại.")
            : category;
    }

    /// <summary>Thêm thể loại.</summary>
    /// <param name="request">Tên thể loại.</param>
    /// <param name="cancellationToken">Hủy khi client ngắt kết nối.</param>
    /// <response code="201">Đã thêm. Header Location trỏ tới thể loại mới.</response>
    /// <response code="400">Dữ liệu không hợp lệ.</response>
    /// <response code="409">Tên thể loại đã tồn tại.</response>
    [HttpPost]
    [Consumes(MediaTypeNames.Application.Json)]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<CategoryResponse>> Create(CategoryRequest request, CancellationToken cancellationToken)
    {
        CategoryResponse created = await categories.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
