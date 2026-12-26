using LibraryManagement.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Api.Tests;

/// <summary>Kiểm tra script CREATE TABLE mà EF Core sinh cho SQL Server (không cần kết nối thật).</summary>
public sealed class SchemaTests
{
    private static readonly Lazy<string> SqlServerScript = new(() =>
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=unused;Database=unused")
            .Options;

        using var db = new AppDbContext(options);
        return db.Database.GenerateCreateScript();
    });

    [Theory]
    [InlineData("CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])")]
    [InlineData("CONSTRAINT [PK_Books] PRIMARY KEY ([Id])")]
    [InlineData("[Name] nvarchar(100) NOT NULL")]
    [InlineData("[Title] nvarchar(200) NOT NULL")]
    [InlineData("[Author] nvarchar(150) NOT NULL")]
    [InlineData("[Price] decimal(18,2) NOT NULL")]
    [InlineData("[Quantity] int NOT NULL")]
    [InlineData("[CategoryId] int NOT NULL")]
    [InlineData("CONSTRAINT [CK_Books_Price_Positive] CHECK ([Price] > 0)")]
    [InlineData("CONSTRAINT [CK_Books_Quantity_NonNegative] CHECK ([Quantity] >= 0)")]
    [InlineData("CONSTRAINT [FK_Books_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id])")]
    [InlineData("CREATE UNIQUE INDEX [IX_Categories_Name] ON [Categories] ([Name])")]
    [InlineData("CREATE INDEX [IX_Books_CategoryId] ON [Books] ([CategoryId])")]
    [InlineData("CREATE INDEX [IX_Books_Price] ON [Books] ([Price])")]
    public void SqlServerScript_Contains(string expected) =>
        Assert.Contains(expected, SqlServerScript.Value, StringComparison.Ordinal);

    [Fact]
    public void SqlServerScript_HasNoCascadeDelete() =>
        Assert.DoesNotContain("ON DELETE CASCADE", SqlServerScript.Value, StringComparison.Ordinal);
}
