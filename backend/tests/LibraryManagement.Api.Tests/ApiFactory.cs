using LibraryManagement.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LibraryManagement.Api.Tests;

/// <summary>
/// Chạy toàn bộ API trong bộ nhớ (đúng Program.cs, middleware, controller, EnsureCreated),
/// chỉ thay SQL Server bằng SQLite in-memory để mỗi test có một database sạch.
/// </summary>
public sealed class ApiFactory(string environment = "Testing") : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment(environment);
        builder.ConfigureTestServices(services =>
        {
            // EF Core 9+ lưu cấu hình UseSqlServer trong IDbContextOptionsConfiguration: phải gỡ cả hai
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options
                .UseSqlite(_connection)
                .ReplaceService<IModelCustomizer, SqliteDecimalModelCustomizer>());
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }

    /// <summary>
    /// SQLite không có kiểu decimal (EF lưu dạng TEXT nên so sánh và sắp xếp theo giá không chính xác).
    /// Chỉ trong test, lưu decimal thành REAL; SQL Server thật vẫn dùng decimal(18,2).
    /// </summary>
    private sealed class SqliteDecimalModelCustomizer(ModelCustomizerDependencies dependencies)
        : ModelCustomizer(dependencies)
    {
        public override void Customize(ModelBuilder modelBuilder, DbContext context)
        {
            base.Customize(modelBuilder, context);

            IEnumerable<IMutableProperty> decimals = modelBuilder.Model.GetEntityTypes()
                .SelectMany(entity => entity.GetProperties())
                .Where(property => property.ClrType == typeof(decimal));

            foreach (IMutableProperty property in decimals)
            {
                property.SetValueConverter(typeof(DecimalToDoubleConverter));
            }
        }
    }

    private sealed class DecimalToDoubleConverter() : ValueConverter<decimal, double>(
        value => (double)value,
        value => (decimal)value);
}
