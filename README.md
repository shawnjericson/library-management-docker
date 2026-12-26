# Deploy Library Management System · Docker Compose

Đóng gói toàn bộ hệ thống quản lý sách của thư viện thành 3 container chạy bằng **một lệnh**: Frontend (HTML, CSS, JavaScript trên **Nginx**), Backend (**ASP.NET Core Web API**, bài Session 06) và **SQL Server**.
Đây là bài tập về nhà **Docker Practice (E09C): Deploy Library Management System**, môn Developing Microsoft Azure Solutions.

| MSSV | Họ tên |
| --- | --- |
| Student1642507 | Đặng Lê Tuấn Anh |

![Giao diện quản lý sách](docs/02-them-sach.png)

## Chạy nhanh

Yêu cầu: chỉ cần Docker Desktop. Không cần cài .NET, SQL Server hay Nginx, không cần tạo file cấu hình nào.

```powershell
docker compose up -d --build
```

Sau đó mở **http://localhost:8080**

Lần chạy đầu mất vài phút để tải image nền và build. SQL Server cần khoảng 20 giây để khởi động; Backend và Frontend tự chờ theo đúng thứ tự.

## Kiến trúc

```mermaid
flowchart LR
    U["Trình duyệt<br/>http://localhost:8080"]

    subgraph FN["Network: frontend-net"]
        FE["frontend<br/>Nginx · HTML, CSS, JS<br/>cổng 80"]
        BE["backend<br/>ASP.NET Core Web API<br/>cổng 8080"]
    end

    subgraph BN["Network: backend-net (internal)"]
        DB[("sqlserver<br/>SQL Server 2022<br/>cổng 1433")]
    end

    V1[("Volume db-data<br/>dữ liệu database")]
    V2[("Volume db-secret<br/>mật khẩu sa")]

    U -->|"8080:80"| FE
    FE -->|"/api/... (reverse proxy)"| BE
    BE -->|"sqlserver,1433"| DB
    DB --- V1
    DB -.-> V2
    BE -.-> V2
```

| Service | Image | Cổng mở ra máy host | Network |
| --- | --- | --- | --- |
| `frontend` | `library-frontend:1.0` (từ `nginx:1.29-alpine`, 93 MB) | `8080` → `80` | `frontend-net` |
| `backend` | `library-backend:1.0` (từ `dotnet/aspnet:10.0`, 455 MB) | Không mở | `frontend-net`, `backend-net` |
| `sqlserver` | `mcr.microsoft.com/mssql/server:2022-latest` | Không mở | `backend-net` |
| `secret-init` | `busybox:1.37` | Không mở | Không có network |

Trình duyệt chỉ nói chuyện với Nginx. Nginx trả file tĩnh và chuyển tiếp mọi request `/api/...` sang Backend, nên không cần cấu hình CORS và không cần mở cổng của Backend.

## Bài 1 · Frontend

Mã nguồn: [`frontend/`](frontend) — [`index.html`](frontend/index.html), [`css/style.css`](frontend/css/style.css), [`js/app.js`](frontend/js/app.js). JavaScript thuần, không dùng thư viện.

| Chức năng | Cách thực hiện |
| --- | --- |
| Hiển thị danh sách sách | `GET /api/books`, hiển thị dạng bảng kèm tên thể loại; ô tìm kiếm gọi `GET /api/books?keyword=…` |
| Thêm sách | Form bên trái gọi `POST /api/books`; danh sách thể loại lấy từ `GET /api/categories` |
| Xóa sách | Nút **Xóa** trên từng dòng, hỏi xác nhận rồi gọi `DELETE /api/books/{id}` |
| Thêm thể loại (phụ) | `POST /api/categories`, để thêm được sách kể cả khi database chưa có thể loại nào |

- Lỗi validate do API trả về (`400`) hiện ngay dưới field tương ứng.
- Dữ liệu người dùng nhập được đưa lên trang bằng `textContent`, không chèn như HTML (chống XSS).

## Bài 2 · Docker

### Dockerfile cho Backend

[`backend/Dockerfile`](backend/Dockerfile) build theo 2 giai đoạn: build bằng .NET SDK, chạy bằng ASP.NET Core Runtime.

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props .editorconfig ./
COPY src/LibraryManagement.Api/LibraryManagement.Api.csproj src/LibraryManagement.Api/
RUN dotnet restore src/LibraryManagement.Api/LibraryManagement.Api.csproj
COPY src/LibraryManagement.Api/ src/LibraryManagement.Api/
RUN dotnet publish src/LibraryManagement.Api/LibraryManagement.Api.csproj \
    --configuration Release --no-restore --output /app/publish -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
HEALTHCHECK --interval=10s --timeout=3s --start-period=20s --retries=6 \
  CMD bash -c 'exec 3<>/dev/tcp/127.0.0.1/8080 && printf "GET /health HTTP/1.0\r\n\r\n" >&3 && grep -q " 200 " <&3'
ENTRYPOINT ["dotnet", "LibraryManagement.Api.dll"]
```

- Image cuối không có SDK và source code; ứng dụng chạy bằng user thường, không phải `root`.
- `HEALTHCHECK` gọi `/health`: API chỉ mở cổng sau khi đã kết nối database và tạo bảng, nên Frontend chỉ khởi động khi Backend thật sự sẵn sàng.

### Dockerfile cho Frontend

[`frontend/Dockerfile`](frontend/Dockerfile):

```dockerfile
FROM nginx:1.29-alpine
COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY index.html favicon.svg /usr/share/nginx/html/
COPY css/ /usr/share/nginx/html/css/
COPY js/ /usr/share/nginx/html/js/
ENV BACKEND_URL=http://backend:8080
EXPOSE 80
HEALTHCHECK --interval=10s --timeout=3s --retries=5 \
  CMD wget -q -O /dev/null http://127.0.0.1/ || exit 1
```

Cấu hình Nginx ([`default.conf.template`](frontend/nginx/default.conf.template)) là template: `${BACKEND_URL}` được thay bằng biến môi trường khi container khởi động.

```nginx
location /api/ {
    proxy_pass ${BACKEND_URL};
}
```

### Docker Compose

[`docker-compose.yml`](docker-compose.yml) khai báo 3 service chính, 2 network và 2 volume. Thứ tự khởi động được bảo đảm bằng `depends_on` kèm điều kiện:

`secret-init` (chạy xong) → `sqlserver` (healthy) → `backend` (healthy) → `frontend`

### Network

| Network | Service | Mục đích |
| --- | --- | --- |
| `frontend-net` | `frontend`, `backend` | Nginx gọi Backend bằng tên `backend` |
| `backend-net` (`internal: true`) | `backend`, `sqlserver` | Backend gọi database bằng tên `sqlserver`; mạng không có đường ra Internet |

`frontend` không thuộc `backend-net` nên không kết nối được tới SQL Server. `sqlserver` không có mục `ports` nên cổng 1433 không mở ra máy host.

### Volume

| Volume | Gắn vào | Nội dung |
| --- | --- | --- |
| `db-data` | `sqlserver`: `/var/opt/mssql` | File dữ liệu của SQL Server |
| `db-secret` | `sqlserver`, `backend`: `/run/db-secret` (chỉ đọc) | File `sa_password` |

### Environment Variables

| Service | Biến | Giá trị | Ý nghĩa |
| --- | --- | --- | --- |
| `sqlserver` | `ACCEPT_EULA` | `Y` | Chấp nhận điều khoản của SQL Server |
| `sqlserver` | `MSSQL_PID` | `Developer` | Phiên bản SQL Server |
| `backend` | `ASPNETCORE_ENVIRONMENT` | `Production` | Môi trường chạy |
| `backend` | `ConnectionStrings__LibraryDb` | `Server=sqlserver,1433;Database=LibraryManagement;User Id=sa;…` | Connection string, **không có mật khẩu** |
| `backend` | `Database__PasswordFile` | `/run/db-secret/sa_password` | File chứa mật khẩu database |
| `backend` | `Database__SeedSampleData` | `true` | Nạp 3 thể loại và 7 sách mẫu khi database còn trống |
| `frontend` | `BACKEND_URL` | `http://backend:8080` | Địa chỉ Backend để Nginx chuyển tiếp `/api/` |

Cổng Frontend, tên database, dữ liệu mẫu, môi trường và phiên bản SQL Server đổi được bằng file `.env` (không bắt buộc), xem [`.env.example`](.env.example).

### Mật khẩu database

Mật khẩu `sa` **không nằm ở đâu trong repository**: không có trong source code, `appsettings.json`, Dockerfile, `docker-compose.yml` hay biến môi trường.

1. Service `secret-init` chạy một lần: nếu volume `db-secret` chưa có file `sa_password` thì sinh một mật khẩu ngẫu nhiên (36 ký tự hex từ `/dev/urandom`, thêm chữ hoa và số cho đủ quy tắc của SQL Server) rồi ghi vào đó.
2. `sqlserver` đọc file này để đặt mật khẩu `sa` khi khởi động.
3. `backend` nhận connection string không có mật khẩu qua biến môi trường, đọc mật khẩu từ file lúc khởi động và ghép vào bằng `SqlConnectionStringBuilder` ([`DatabaseConnection.cs`](backend/src/LibraryManagement.Api/Infrastructure/DatabaseConnection.cs)).

Nhờ vậy mỗi máy triển khai có một mật khẩu riêng mà người triển khai không phải tạo file hay nhập gì. Kiểm tra biến môi trường của Backend:

```
ConnectionStrings__LibraryDb=Server=sqlserver,1433;Database=LibraryManagement;User Id=sa;TrustServerCertificate=True;
Database__PasswordFile=/run/db-secret/sa_password
```

## Bài 3 · Kiểm tra hệ thống

### Khởi chạy bằng Docker Compose

```powershell
docker compose up -d --build
```

```powershell
docker compose ps -a
```

```
SERVICE       IMAGE                                        STATUS                          PORTS
backend       library-backend:1.0                          Up 33 seconds (healthy)         8080/tcp
frontend      library-frontend:1.0                         Up 20 seconds (healthy)         0.0.0.0:8080->80/tcp, [::]:8080->80/tcp
secret-init   busybox:1.37                                 Exited (0) About a minute ago
sqlserver     mcr.microsoft.com/mssql/server:2022-latest   Up About a minute (healthy)
```

Log của Backend lần chạy đầu:

```
info: LibraryManagement.Api.Data.DatabaseInitializer[1]
      Đã tạo database 'LibraryManagement' với các bảng Categories, Books.
info: LibraryManagement.Api.Data.DatabaseInitializer[3]
      Đã thêm 10 bản ghi dữ liệu mẫu.
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://[::]:8080
```

### Kiểm tra các chức năng trên Frontend

Các bước dưới đây được chạy trên trình duyệt Chrome tại `http://localhost:8080`:

| # | Thao tác | Kết quả |
| --- | --- | --- |
| 1 | Mở trang | Hiển thị 7 sách mẫu, trạng thái "Đã kết nối API" |
| 2 | Thêm thể loại "Kỹ năng sống" | Thể loại mới xuất hiện và được chọn sẵn trong form |
| 3 | Thêm sách "Đắc Nhân Tâm", Dale Carnegie, 86.000, số lượng 15 | Dòng mới (mã 8) xuất hiện cuối bảng |
| 4 | Bấm **Thêm sách** với tên trống, giá 0 | API trả `400`; lỗi hiện dưới từng field; không có gì được lưu |
| 5 | Xóa sách "Số đỏ" | Dòng biến mất, còn 7 sách |
| 6 | Tìm "carnegie" | Còn đúng 1 dòng: Đắc Nhân Tâm |

Danh sách sách:

![Danh sách sách](docs/01-danh-sach.png)

Thêm sách:

![Thêm sách](docs/02-them-sach.png)

Dữ liệu sai:

![Dữ liệu sai](docs/03-du-lieu-sai.png)

Xóa sách:

![Xóa sách](docs/04-xoa-sach.png)

### Dữ liệu không mất khi tạo lại Container mà vẫn giữ Volume

Sau các bước trên (đã thêm "Đắc Nhân Tâm", đã xóa "Số đỏ"), xóa toàn bộ container rồi tạo lại:

```powershell
docker compose down
```

```powershell
docker volume ls --filter name=library
```

```
VOLUME NAME         DRIVER
library_db-data     local
library_db-secret   local
```

```powershell
docker compose up -d
```

`docker compose down` xóa container và network nhưng giữ volume. Container mới gắn lại đúng hai volume cũ. Log của Backend lần này là "Đã kết nối", không phải "Đã tạo":

```
info: LibraryManagement.Api.Data.DatabaseInitializer[2]
      Đã kết nối database 'LibraryManagement'.
```

Kết quả `GET /api/books` trước và sau khi tạo lại giống hệt nhau (7 sách): "Đắc Nhân Tâm" vẫn còn, "Số đỏ" không quay lại.

![Sau khi tạo lại container](docs/05-sau-khi-tao-lai-container.png)

Toàn bộ kết quả lệnh: [`docs/volume-test.txt`](docs/volume-test.txt).

Muốn xóa cả dữ liệu để bắt đầu lại từ đầu:

```powershell
docker compose down -v
```

`-v` xóa cả hai volume cùng lúc. Không xóa riêng `db-secret` mà giữ `db-data`: mật khẩu mới sẽ không khớp với mật khẩu `sa` đã lưu trong database cũ.

## Đối chiếu yêu cầu đề bài

| Yêu cầu | Thực hiện |
| --- | --- |
| Sử dụng lại Library Management API ở Session 06 | [`backend/`](backend): giữ nguyên API, thêm đọc mật khẩu từ file và endpoint `/health` |
| **Bài 1** · Hiển thị danh sách sách, thêm sách, xóa sách | [`frontend/`](frontend) |
| **Bài 2** · Dockerfile cho Backend | [`backend/Dockerfile`](backend/Dockerfile) |
| **Bài 2** · Dockerfile cho Frontend | [`frontend/Dockerfile`](frontend/Dockerfile) |
| **Bài 2** · Docker Compose chạy Frontend, Backend và SQL Server | [`docker-compose.yml`](docker-compose.yml) |
| **Bài 2** · Cấu hình Network, Volume và Environment Variables | `frontend-net`, `backend-net`; `db-data`, `db-secret`; bảng biến môi trường ở trên |
| **Bài 3** · Khởi chạy toàn bộ hệ thống bằng Docker Compose | `docker compose up -d --build` |
| **Bài 3** · Kiểm tra các chức năng trên Frontend | 6 bước và 4 ảnh ở trên |
| **Bài 3** · Dữ liệu không mất khi tạo lại Container mà vẫn giữ Volume | `docker compose down` rồi `docker compose up -d`, dữ liệu giống hệt |
| Không cấu hình cứng mật khẩu database trong source code | Mật khẩu sinh ngẫu nhiên vào volume `db-secret`, Backend đọc từ file |
| Backend kết nối SQL Server thông qua Docker Network | `Server=sqlserver,1433` trong `backend-net` |
| Không mở port SQL Server ra bên ngoài | `sqlserver` không có `ports`; `backend-net` là mạng `internal` |

## Cấu trúc

```
├─ docker-compose.yml          3 service + secret-init, 2 network, 2 volume
├─ .env.example                Giá trị mặc định có thể đổi (không bắt buộc)
├─ frontend/
│  ├─ Dockerfile               Nginx + file tĩnh
│  ├─ nginx/default.conf.template   File tĩnh và reverse proxy /api/
│  ├─ index.html
│  ├─ css/style.css
│  └─ js/app.js
├─ backend/
│  ├─ Dockerfile               Multi-stage: SDK để build, Runtime để chạy
│  ├─ src/LibraryManagement.Api     Web API của Session 06
│  └─ tests/LibraryManagement.Api.Tests   71 test xUnit
└─ docs/                       Ảnh chụp giao diện và kết quả lệnh
```

## Chạy Backend không dùng Docker

Backend vẫn chạy trực tiếp được như ở Session 06 (SQL Server local, đăng nhập Windows):

```powershell
dotnet run --project backend/src/LibraryManagement.Api
```

Swagger UI: http://localhost:5081/swagger. Chạy test:

```powershell
dotnet test backend
```
