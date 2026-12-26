using LibraryManagement.Api.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace LibraryManagement.Api.Tests;

/// <summary>Mật khẩu database được đọc từ file lúc chạy (Docker), không nằm trong cấu hình.</summary>
public sealed class DatabaseConnectionTests : IDisposable
{
    private const string WithoutPassword = "Server=sqlserver,1433;Database=Library;User Id=sa;TrustServerCertificate=True";

    private readonly string _passwordFile = Path.Combine(Path.GetTempPath(), $"sa_password_{Guid.NewGuid():N}");

    public void Dispose() => File.Delete(_passwordFile);

    private static IConfiguration Configuration(string? connectionString, string? passwordFile) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:LibraryDb"] = connectionString,
                [DatabaseConnection.PasswordFileKey] = passwordFile,
            })
            .Build();

    [Fact]
    public void NoPasswordFile_ReturnsConnectionStringUnchanged()
    {
        const string trusted = "Server=localhost;Database=Library;Trusted_Connection=True";

        Assert.Equal(trusted, DatabaseConnection.Resolve(Configuration(trusted, passwordFile: null)));
    }

    [Fact]
    public void PasswordFile_AddsTrimmedPassword()
    {
        File.WriteAllText(_passwordFile, "S3cret-From-File\n");

        var result = new SqlConnectionStringBuilder(DatabaseConnection.Resolve(Configuration(WithoutPassword, _passwordFile)));

        Assert.Equal(("sqlserver,1433", "sa", "S3cret-From-File"), (result.DataSource, result.UserID, result.Password));
    }

    [Fact]
    public void MissingPasswordFile_Throws()
    {
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => DatabaseConnection.Resolve(Configuration(WithoutPassword, _passwordFile)));

        Assert.Contains("Không tìm thấy file mật khẩu", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EmptyPasswordFile_Throws()
    {
        File.WriteAllText(_passwordFile, "  \n");

        Assert.Throws<InvalidOperationException>(() => DatabaseConnection.Resolve(Configuration(WithoutPassword, _passwordFile)));
    }

    [Fact]
    public void MissingConnectionString_Throws() =>
        Assert.Throws<InvalidOperationException>(() => DatabaseConnection.Resolve(Configuration(null, null)));
}
