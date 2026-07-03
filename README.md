# Hệ Thống Thu Thập Và Xử Lý Dữ Liệu VnExpress (Thể Thao)

Hệ thống Web Crawler thu thập bài viết từ chuyên mục **Thể thao** của VnExpress, sử dụng kiến trúc **Producer-Consumer** với **RabbitMQ** và lưu trữ vào **MySQL**.

## Cấu trúc dự án

```
Assignment/
├── docker-compose.yml              # MySQL + RabbitMQ
├── VnExpressCrawler.sln
└── src/
    ├── VnExpressCrawler.Data/      # Model Article, DbContext, Migrations
    ├── VnExpressCrawler.Shared/    # Hằng số RabbitMQ, Options
    ├── VnExpressCrawler.Producer/  # Crawler Service (gửi URL vào queue)
    └── VnExpressCrawler.Consumer/  # Processor Service (xử lý & lưu DB)
```

## Yêu cầu hệ thống

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- **XAMPP** (MySQL) + **RabbitMQ** đã cài trên Windows
- Hoặc dùng [Docker Desktop](https://www.docker.com/products/docker-desktop/) thay thế

## Cách chạy với XAMPP + RabbitMQ (khuyến nghị)

### Bước 1: Bật dịch vụ

1. **RabbitMQ Service - start** (đã cài sẵn trên máy)
2. **XAMPP Control Panel** → Start **MySQL**
3. Mở http://localhost/phpmyadmin → tạo database **`vnexpress_crawler`**

Connection string mặc định (XAMPP):
```
Server=localhost;Port=3306;Database=vnexpress_crawler;User=root;Password=;
```

### Bước 2: Chạy Consumer (terminal 1)

```powershell
cd c:\Users\duong\OneDrive\Desktop\Assignment
dotnet run --project src\VnExpressCrawler.Consumer
```

### Bước 3: Chạy Producer (terminal 2)

```powershell
cd c:\Users\duong\OneDrive\Desktop\Assignment
dotnet run --project src\VnExpressCrawler.Producer
```

### Bước 4: Kiểm tra

- Log Consumer: `Đã lưu bài viết: [Tiêu đề]`
- phpMyAdmin → `vnexpress_crawler` → bảng `articles`

### Dừng hệ thống (quan trọng)

**Đừng chỉ đóng tab terminal** — app vẫn chạy ngầm. Dùng một trong hai cách:

1. Vào tab terminal đang chạy → bấm **`Ctrl + C`**
2. Hoặc chạy script:
```powershell
cd c:\Users\duong\OneDrive\Desktop\Assignment
.\stop.ps1
```

### Khi nào cần `dotnet build`?

| Tình huống | Lệnh |
|------------|------|
| Chạy bài tập / demo | Chỉ cần `dotnet run` — **không cần build** |
| Sửa code xong muốn compile lại | Chạy `.\build.ps1` (tự dừng app rồi build) |

> **Lỗi `file is locked by VnExpressCrawler.Consumer`:** Không phải lỗi code. Xảy ra khi build trong lúc Consumer/Producer vẫn chạy. Chạy `.\stop.ps1` rồi build lại.

---

## Cách chạy với Docker (tùy chọn)

Mở terminal tại thư mục `Assignment` và chạy:

```powershell
docker compose up -d
```

Đợi khoảng 30 giây để MySQL và RabbitMQ khởi động hoàn tất.

- **RabbitMQ Management UI:** http://localhost:15672 (guest / guest)
- **MySQL:** `localhost:3306`, user `root`, password `root123`, database `vnexpress_crawler`

### Bước 2: Tạo database (Migration)

```powershell
cd c:\Users\duong\OneDrive\Desktop\Assignment
dotnet ef migrations add InitialCreate --project src\VnExpressCrawler.Data --startup-project src\VnExpressCrawler.Consumer
```

> Consumer tự động chạy migration khi khởi động. Bước này chỉ cần chạy **lần đầu** để tạo file migration.

### Bước 3: Chạy Consumer (Processor)

Mở **terminal 1**:

```powershell
cd c:\Users\duong\OneDrive\Desktop\Assignment
dotnet run --project src\VnExpressCrawler.Consumer
```

Bạn sẽ thấy log:
```
Consumer đang lắng nghe hàng đợi: vnexpress.article.urls
```

### Bước 4: Chạy Producer (Crawler)

Mở **terminal 2**:

```powershell
cd c:\Users\duong\OneDrive\Desktop\Assignment
dotnet run --project src\VnExpressCrawler.Producer
```

Bạn sẽ thấy log:
```
Đang truy cập chuyên mục Thể thao: https://vnexpress.net/the-thao
Đã tìm thấy X liên kết bài viết hợp lệ.
Đã gửi URL vào hàng đợi: ...
```

### Bước 5: Kiểm tra kết quả

**Trong terminal Consumer:**
```
Đang xử lý URL: https://vnexpress.net/the-thao/...
Đã lưu bài viết: [Tiêu đề bài viết]
```

**Trong MySQL:**
```sql
USE vnexpress_crawler;
SELECT Id, Title, Url, CrawledAt FROM Articles LIMIT 10;
```

**Trong RabbitMQ UI:** http://localhost:15672 → Queues → `vnexpress.article.urls`

### Chạy nhiều Consumer (đa nhiệm)

Mở thêm terminal và chạy lại Consumer:

```powershell
dotnet run --project src\VnExpressCrawler.Consumer
```

Hệ thống đảm bảo **idempotency** qua Unique Index trên `Url` — không tạo bản ghi trùng lặp.

## Cấu hình

### Producer (`src/VnExpressCrawler.Producer/appsettings.json`)

| Key | Mô tả | Mặc định |
|-----|-------|----------|
| `Crawler:CategoryUrl` | URL chuyên mục | `https://vnexpress.net/the-thao` |
| `Crawler:CrawlIntervalMinutes` | Chu kỳ crawl (phút) | `30` |
| `Crawler:MaxArticlesPerRun` | Số bài tối đa mỗi lần | `50` |
| `RabbitMQ:*` | Cấu hình RabbitMQ | localhost:5672 |

### Consumer (`src/VnExpressCrawler.Consumer/appsettings.json`)

| Key | Mô tả |
|-----|-------|
| `ConnectionStrings:DefaultConnection` | Chuỗi kết nối MySQL |
| `RabbitMQ:*` | Cấu hình RabbitMQ |

## Tính năng đã triển khai

| Yêu cầu | Trạng thái |
|---------|------------|
| Model Article + EF Core + Migration | ✅ |
| Data Validation (Required, StringLength, Unique URL) | ✅ |
| Crawler HtmlAgilityPack + lọc URL VnExpress | ✅ |
| RabbitMQ durable queue, gửi byte[] | ✅ |
| Consumer BasicQos (prefetchCount=1) | ✅ |
| Bóc tách Title, Description, Content | ✅ |
| IServiceScopeFactory cho DbContext | ✅ |
| Try-catch + Error Queue + BasicAck | ✅ |
| Đa Consumer idempotency | ✅ |
| Clean Code + DI + Logging | ✅ |

## Dừng hệ thống

```powershell
# Dừng Producer/Consumer: Ctrl+C trong terminal

# Dừng Docker
docker compose down
```
