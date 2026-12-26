using System.ComponentModel.DataAnnotations;
using LibraryManagement.Api.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Api.Infrastructure;

/// <summary>
/// Chuyển lỗi nghiệp vụ thành response chuẩn RFC 7807 (ProblemDetails).
/// Lỗi không lường trước được để handler mặc định trả về 500, không lộ chi tiết ra ngoài.
/// </summary>
public sealed partial class ApiExceptionHandler(
    ProblemDetailsFactory problemDetailsFactory,
    IProblemDetailsService problemDetailsService,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public const string ValidationTitle = "Dữ liệu không hợp lệ.";
    public const string ConflictTitle = "Dữ liệu bị trùng.";

    // 2601: trùng unique index, 2627: trùng unique constraint
    private static readonly int[] UniqueViolationNumbers = [2601, 2627];

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        // Tạo qua ProblemDetailsFactory để có cùng format (type, traceId) với lỗi trả về từ controller
        ProblemDetails? problem = exception switch
        {
            ValidationException validation => CreateValidationProblem(httpContext, validation),
            ConflictException conflict => problemDetailsFactory.CreateProblemDetails(
                httpContext, StatusCodes.Status409Conflict, ConflictTitle, detail: conflict.Message),
            // Hai request cùng lúc vượt qua bước kiểm tra trùng: unique index trong database chặn lại
            DbUpdateException { InnerException: SqlException sql } when UniqueViolationNumbers.Contains(sql.Number) =>
                problemDetailsFactory.CreateProblemDetails(
                    httpContext, StatusCodes.Status409Conflict, ConflictTitle, detail: "Tên thể loại đã tồn tại."),
            _ => null,
        };

        if (problem is null)
        {
            return false;
        }

        LogHandled(logger, problem.Status ?? 0, exception.Message);
        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status400BadRequest;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private ValidationProblemDetails CreateValidationProblem(HttpContext httpContext, ValidationException exception)
    {
        string message = exception.ValidationResult.ErrorMessage ?? exception.Message;
        var modelState = new ModelStateDictionary();
        foreach (string member in exception.ValidationResult.MemberNames.DefaultIfEmpty(string.Empty))
        {
            modelState.AddModelError(member, message);
        }

        return problemDetailsFactory.CreateValidationProblemDetails(
            httpContext, modelState, StatusCodes.Status400BadRequest, ValidationTitle);
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Request bị từ chối ({StatusCode}): {Reason}")]
    private static partial void LogHandled(ILogger logger, int statusCode, string reason);
}
