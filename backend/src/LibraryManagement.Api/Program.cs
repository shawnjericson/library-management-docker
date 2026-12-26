using LibraryManagement.Api.Data;
using LibraryManagement.Api.Infrastructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddLibraryManagement(builder.Configuration);
builder.Services.AddApiPresentation();

WebApplication app = builder.Build();

// Bài 1: tạo database và các bảng bằng EnsureCreated() trước khi nhận request
await app.InitializeDatabaseAsync();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Library Management API v1");
        options.DocumentTitle = "Library Management API";
    });
}

app.MapControllers();

// Docker dùng endpoint này để biết API đã sẵn sàng (đã kết nối được database)
app.MapGet("/health", () => Results.Text("OK")).ExcludeFromDescription();

await app.RunAsync();
