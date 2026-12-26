using Microsoft.Data.SqlClient;

namespace LibraryManagement.Api.Infrastructure;

/// <summary>
/// Tạo connection string lúc chạy. Mật khẩu database không nằm trong source code hay appsettings.json:
/// khi chạy bằng Docker, connection string (không có mật khẩu) đến từ biến môi trường
/// <c>ConnectionStrings__LibraryDb</c> và mật khẩu được đọc từ file mà <c>Database__PasswordFile</c> trỏ tới.
/// </summary>
public static class DatabaseConnection
{
    public const string ConnectionStringName = "LibraryDb";
    public const string PasswordFileKey = "Database:PasswordFile";

    public static string Resolve(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        string connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Thiếu connection string '{ConnectionStringName}'.");

        string? passwordFile = configuration[PasswordFileKey];
        if (string.IsNullOrWhiteSpace(passwordFile))
        {
            // Máy dev: đăng nhập Windows (Trusted_Connection), không cần mật khẩu
            return connectionString;
        }

        if (!File.Exists(passwordFile))
        {
            throw new InvalidOperationException($"Không tìm thấy file mật khẩu database '{passwordFile}' ({PasswordFileKey}).");
        }

        string password = File.ReadAllText(passwordFile).Trim();
        if (password.Length == 0)
        {
            throw new InvalidOperationException($"File mật khẩu database '{passwordFile}' rỗng.");
        }

        return new SqlConnectionStringBuilder(connectionString) { Password = password }.ConnectionString;
    }
}
