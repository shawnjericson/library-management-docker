using System.Net.Mime;
using LibraryManagement.Api.Contracts;
using LibraryManagement.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.Controllers;

/// <summary>Quản lý sách, tìm kiếm và lọc sách.</summary>
[ApiController]
[Route("api/books")]
public sealed class BooksController(BookService books) : ControllerBase
{
    /// <summary>Danh sách sách kèm tên thể loại; tìm theo tên hoặc tác giả, lọc theo thể loại và khoảng giá.</summary>
    /// <remarks>
    /// Không truyền tham số: trả về tất cả sách. Các tham số kết hợp được với nhau, ví dụ:
    ///
    ///     GET /api/books?keyword=clean
    ///     GET /api/books?categoryId=1
    ///     GET /api/books?minPrice=50000&amp;maxPrice=150000
    ///     GET /api/books?keyword=sử&amp;categoryId=2&amp;maxPrice=200000
    /// </remarks>
    /// <param name="query">Điều kiện tìm kiếm và lọc.</param>
    /// <param name="cancellationToken">Hủy khi client ngắt kết nối.</param>
    /// <response code="200">Danh sách sách thỏa điều kiện (có thể rỗng).</response>
    /// <response code="400">Điều kiện không hợp lệ, ví dụ giá thấp nhất lớn hơn giá cao nhất.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<BookResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    public async Task<IReadOnlyList<BookResponse>> Search([FromQuery] BookQuery query, CancellationToken cancellationToken) =>
        await books.SearchAsync(query, cancellationToken);

    /// <summary>Xem sách theo Id.</summary>
    /// <param name="id">Mã sách.</param>
    /// <param name="cancellationToken">Hủy khi client ngắt kết nối.</param>
    /// <response code="200">Sách tìm được, kèm tên thể loại.</response>
    /// <response code="404">Không có sách với Id này.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<BookResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<BookResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        BookResponse? book = await books.GetByIdAsync(id, cancellationToken);
        return book is null ? BookNotFound(id) : book;
    }

    /// <summary>Thêm sách.</summary>
    /// <param name="request">Thông tin sách. Thể loại phải tồn tại.</param>
    /// <param name="cancellationToken">Hủy khi client ngắt kết nối.</param>
    /// <response code="201">Đã thêm. Header Location trỏ tới sách mới.</response>
    /// <response code="400">Dữ liệu không hợp lệ hoặc thể loại không tồn tại.</response>
    [HttpPost]
    [Consumes(MediaTypeNames.Application.Json)]
    [ProducesResponseType<BookResponse>(StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<BookResponse>> Create(BookRequest request, CancellationToken cancellationToken)
    {
        BookResponse created = await books.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Sửa toàn bộ thông tin sách.</summary>
    /// <param name="id">Mã sách.</param>
    /// <param name="request">Thông tin mới. Thể loại phải tồn tại.</param>
    /// <param name="cancellationToken">Hủy khi client ngắt kết nối.</param>
    /// <response code="200">Đã cập nhật, trả về dữ liệu mới.</response>
    /// <response code="400">Dữ liệu không hợp lệ hoặc thể loại không tồn tại.</response>
    /// <response code="404">Không có sách với Id này.</response>
    [HttpPut("{id:int}")]
    [Consumes(MediaTypeNames.Application.Json)]
    [ProducesResponseType<BookResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<BookResponse>> Update(int id, BookRequest request, CancellationToken cancellationToken)
    {
        BookResponse? updated = await books.UpdateAsync(id, request, cancellationToken);
        return updated is null ? BookNotFound(id) : updated;
    }

    /// <summary>Xóa sách.</summary>
    /// <param name="id">Mã sách.</param>
    /// <param name="cancellationToken">Hủy khi client ngắt kết nối.</param>
    /// <response code="204">Đã xóa.</response>
    /// <response code="404">Không có sách với Id này.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        await books.DeleteAsync(id, cancellationToken) ? NoContent() : BookNotFound(id);

    private ObjectResult BookNotFound(int id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Không tìm thấy.", detail: $"Sách Id = {id} không tồn tại.");
}
