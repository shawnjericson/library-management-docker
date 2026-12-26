using System.Reflection;
using LibraryManagement.Api.Data;
using LibraryManagement.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

namespace LibraryManagement.Api.Infrastructure;

public static class ServiceCollectionExtensions
{
    /// <summary>Database (EF Core + SQL Server) và các service nghiệp vụ.</summary>
    public static IServiceCollection AddLibraryManagement(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = DatabaseConnection.Resolve(configuration);

        // Tự thử lại khi gặp lỗi kết nối tạm thời (cần thiết khi chạy trên Azure SQL)
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(maxRetryCount: 3)));

        services.AddScoped<CategoryService>();
        services.AddScoped<BookService>();
        return services;
    }

    /// <summary>Controller, response lỗi chuẩn ProblemDetails và Swagger.</summary>
    public static IServiceCollection AddApiPresentation(this IServiceCollection services)
    {
        services.AddControllers(options =>
        {
            // Lỗi khi bind dữ liệu (ví dụ ?minPrice=abc, giá trị null) cũng trả về tiếng Việt
            DefaultModelBindingMessageProvider messages = options.ModelBindingMessageProvider;
            messages.SetAttemptedValueIsInvalidAccessor((value, _) => $"Giá trị '{value}' không hợp lệ.");
            messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Giá trị '{value}' không hợp lệ.");
            messages.SetValueMustBeANumberAccessor(_ => "Giá trị phải là số.");
            messages.SetNonPropertyValueMustBeANumberAccessor(() => "Giá trị phải là số.");
            messages.SetValueMustNotBeNullAccessor(_ => "Giá trị không được để trống.");
            messages.SetMissingRequestBodyRequiredValueAccessor(() => "Thiếu dữ liệu trong body của request.");
        }).ConfigureApiBehaviorOptions(options =>
        {
            // Lỗi DataAnnotations: giữ format ValidationProblemDetails mặc định, chỉ đổi tiêu đề sang tiếng Việt
            options.InvalidModelStateResponseFactory = context =>
            {
                ProblemDetailsFactory factory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
                ValidationProblemDetails problem = factory.CreateValidationProblemDetails(
                    context.HttpContext,
                    context.ModelState,
                    StatusCodes.Status400BadRequest,
                    ApiExceptionHandler.ValidationTitle);

                return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
            };
        });

        services.AddProblemDetails();
        services.AddExceptionHandler<ApiExceptionHandler>();

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Library Management API",
                Version = "v1",
                Description = "Quản lý thể loại và sách · ASP.NET Core 10, EF Core 10, SQL Server.",
            });

            string xmlPath = Path.ChangeExtension(Assembly.GetExecutingAssembly().Location, ".xml");
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }
        });

        return services;
    }
}
