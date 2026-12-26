# syntax=docker/dockerfile:1

# ---- Giai đoạn 1: build và publish bằng .NET SDK ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy các file ảnh hưởng tới restore trước, để layer "dotnet restore" được cache
# và chỉ chạy lại khi danh sách package thay đổi (sửa code không phải tải lại package).
COPY global.json Directory.Build.props .editorconfig ./
COPY src/LibraryManagement.Api/LibraryManagement.Api.csproj src/LibraryManagement.Api/
RUN dotnet restore src/LibraryManagement.Api/LibraryManagement.Api.csproj

COPY src/LibraryManagement.Api/ src/LibraryManagement.Api/
RUN dotnet publish src/LibraryManagement.Api/LibraryManagement.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    -p:UseAppHost=false

# ---- Giai đoạn 2: image chạy, chỉ có ASP.NET Core Runtime (không có SDK và source code) ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Kestrel lắng nghe cổng 8080 trong container; chỉ Frontend (Nginx) gọi tới qua Docker Network
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Chạy bằng user không có quyền root (user "app" có sẵn trong image của Microsoft)
USER $APP_UID

# API chỉ mở cổng sau khi đã kết nối database và tạo bảng xong, nên /health trả 200 nghĩa là đã sẵn sàng
HEALTHCHECK --interval=10s --timeout=3s --start-period=20s --retries=6 \
  CMD bash -c 'exec 3<>/dev/tcp/127.0.0.1/8080 && printf "GET /health HTTP/1.0\r\n\r\n" >&3 && grep -q " 200 " <&3'

ENTRYPOINT ["dotnet", "LibraryManagement.Api.dll"]
