using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Api.Data;

public static partial class DatabaseInitializer
{
    /// <summary>
    /// Tạo database và các bảng bằng <c>EnsureCreated()</c> (Code First).
    /// Ở Development, nạp thêm dữ liệu mẫu nếu chưa có thể loại nào.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        ILogger logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

        bool created = await db.Database.EnsureCreatedAsync();
        string database = db.Database.GetDbConnection().Database;
        if (created)
        {
            LogCreated(logger, database);
        }
        else
        {
            LogConnected(logger, database);
        }

        bool seedSampleData = app.Configuration.GetValue<bool>("Database:SeedSampleData");
        if (seedSampleData && !await db.Categories.AnyAsync())
        {
            db.Categories.AddRange(SampleData.Create());
            int rows = await db.SaveChangesAsync();
            LogSeeded(logger, rows);
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information,
        Message = "Đã tạo database '{Database}' với các bảng Categories, Books.")]
    private static partial void LogCreated(ILogger logger, string database);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Đã kết nối database '{Database}'.")]
    private static partial void LogConnected(ILogger logger, string database);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "Đã thêm {Rows} bản ghi dữ liệu mẫu.")]
    private static partial void LogSeeded(ILogger logger, int rows);
}
