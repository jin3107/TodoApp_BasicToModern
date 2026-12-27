<h1 align="center">TodoApp Basic To Modern</h1>

<p align="center"><b>Quản lý công việc, đi từ CRUD quen thuộc đến một hệ thống gần với thực tế.</b><br>
Đăng nhập bằng cookie, xác minh email bằng OTP, dashboard báo cáo, Redis cache và job nền Quartz.</p>

<p align="center">
  <a href="https://github.com/jin3107/TodoApp_BasicToModern/actions/workflows/ci.yml"><img src="https://github.com/jin3107/TodoApp_BasicToModern/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <img src="https://img.shields.io/badge/.NET-8-a16207" alt=".NET">
  <img src="https://img.shields.io/badge/React-19-a16207" alt="React">
  <img src="https://img.shields.io/badge/Tests-58%20passing-a16207" alt="Tests">
  <img src="https://img.shields.io/badge/Docker-compose-a16207" alt="Docker">
  <a href="LICENSE.txt"><img src="https://img.shields.io/badge/License-MIT-a16207" alt="License"></a>
</p>

<p align="center"><b>Tiếng Việt</b> · <a href="#chạy-nhanh-bằng-docker">Cài đặt</a> · <a href="#kiến-trúc">Kiến trúc</a> · <a href="CHANGELOG.md">Changelog</a></p>

<p align="center"><img src="docs/images/ui-tong-quan.png" alt="Giao diện TodoApp"></p>

> [!NOTE]
> Đây là dự án học tập cá nhân, công khai để tham khảo và hiện không nhận đóng góp.

<table align="center">
  <tr>
    <td align="center" width="25%"><h3>58</h3>test tự động<br><sub>chạy trong CI</sub></td>
    <td align="center" width="25%"><h3>2</h3>vai trò<br><sub>User và SuperAdmin</sub></td>
    <td align="center" width="25%"><h3>Clean</h3>Architecture<br><sub>Domain, Application, Infrastructure, API</sub></td>
    <td align="center" width="25%"><h3>2</h3>image Docker<br><sub>backend và frontend dựng sẵn</sub></td>
  </tr>
</table>

## Tính năng

<table>
  <tr>
    <td width="50%" valign="top"><img src="docs/images/ui-danh-sach.png" alt="Quản lý công việc"><br><b>Quản lý công việc</b><br>Danh sách bên trái, công việc bên phải, lọc theo tiêu đề.</td>
    <td width="50%" valign="top"><img src="docs/images/ui-bao-cao.png" alt="Báo cáo tiến độ"><br><b>Báo cáo tiến độ</b><br>Xu hướng hoàn thành, phân bố ưu tiên và năng suất.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><img src="docs/images/ui-giao-dien-toi.png" alt="Giao diện tối"><br><b>Giao diện tối</b><br>Đổi sáng/tối cho toàn bộ app.</td>
    <td width="50%" valign="top"><img src="docs/images/ui-dang-nhap.png" alt="Đăng nhập"><br><b>Đăng nhập</b><br>Đăng ký có xác minh email bằng OTP.</td>
  </tr>
</table>

- **Todo list và item.** Tìm kiếm, ưu tiên, hạn chót, trạng thái hoàn thành; tạo và sửa ngay trong trang, xóa có hoàn tác.
- **Dashboard.** Tỉ lệ hoàn thành, việc quá hạn, xu hướng và phân bố ưu tiên, biểu đồ SVG/CSS nhẹ.
- **Tài khoản.** JWT trong cookie HttpOnly, refresh token xoay vòng, OTP qua email khi đăng ký và đổi mật khẩu.
- **Phân quyền.** Mỗi người chỉ thấy dữ liệu của mình; SuperAdmin quản lý báo cáo và job.
- **Chạy nền.** Quartz.NET lo báo cáo, nhắc việc, tổng kết tuần và dọn dẹp dữ liệu.
- **Cache.** Redis cho báo cáo tốn tài nguyên, tự chuyển sang memory cache khi không có Redis.
- **Giao diện.** Responsive, sáng/tối, lazy route kèm preload sau đăng nhập.

## Kiến trúc

| Lớp | Công nghệ |
| --- | --- |
| Backend | ASP.NET Core (.NET 8), C#, ASP.NET Core Identity |
| Cơ sở dữ liệu | MySQL 8, EF Core Code First |
| Cache và job | Redis 7, Quartz.NET |
| Frontend | React 19, TypeScript, Vite, Ant Design, Axios, SCSS |
| Khác | MailKit, Serilog |
| Triển khai | Docker Compose, Nginx |

```mermaid
flowchart LR
  Client[React SPA] --> Nginx --> API[Todo.API]
  API --> App[Todo.Application] --> Domain[Todo.Domain]
  Infra[Todo.Infrastructure] -. cài đặt interface .-> App
  Infra --> MySQL[(MySQL)]
  Infra --> Redis[(Redis)]
```

Controller gọi handler trong `Todo.Application`, handler dùng repository interface, `Todo.Infrastructure` cài đặt chúng. Chi tiết: [Architecture](docs/ARCHITECTURE.md) · [Data model](docs/DATA-MODEL.md) · [Cache](docs/CACHE.md) · [Troubleshooting](docs/TROUBLESHOOTING.md)

<details>
<summary><b>Cấu trúc thư mục</b></summary>

```text
TodoApp_BasicToModern/
├── TodoApp.Client/
│   ├── src/
│   │   ├── apis/
│   │   ├── commons/
│   │   ├── components/
│   │   ├── configs/
│   │   ├── interfaces/
│   │   ├── layouts/
│   │   ├── pages/
│   │   └── routes/
│   ├── Dockerfile
│   ├── package.json
│   └── vite.config.ts
├── TodoApp.Server/
│   └── src/
│       ├── MayNghien.Infrastructures/
│       ├── Todo.API/
│       ├── Todo.Application/
│       ├── Todo.Commons/
│       ├── Todo.Domain/
│       ├── Todo.DTOs/
│       ├── Todo.Infrastructure/
│       └── src.sln
├── nginx/
├── .env.example
├── docker-compose.yml.example
├── LICENSE.txt
└── README.md
```

</details>

## Chạy nhanh bằng Docker

Chỉ cần Docker, không cần mã nguồn hay SDK.

```bash
curl -o docker-compose.yml https://raw.githubusercontent.com/jin3107/TodoApp_BasicToModern/master/docker-compose.release.yml
curl -o .env https://raw.githubusercontent.com/jin3107/TodoApp_BasicToModern/master/.env.example
# sửa .env: mật khẩu, JWT_KEY (openssl rand -base64 48), BOOTSTRAP_ADMIN_*
docker compose up -d
```

Mở `http://localhost:8080` (đổi bằng `APP_PORT`). Migration tự chạy ở lần khởi động đầu. Cố định phiên bản bằng `TODOAPP_TAG=1.3.1`.

## Chạy trên máy của bạn

Cần .NET 8 SDK, Node 20.19+ và MySQL 8. Redis 7 là tùy chọn.

<details>
<summary><b>Backend</b></summary>

Từ thư mục gốc:

```powershell
cd TodoApp.Server/src
dotnet restore
```

Cấu hình secret trong `Todo.API`:

```powershell
cd Todo.API
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=TodoApp_BToM;User=root;Password=your_password;"
dotnet user-secrets set "Jwt:Key" "replace-with-a-long-random-secret"
dotnet user-secrets set "Jwt:Issuer" "https://localhost:7196"
dotnet user-secrets set "Jwt:Audience" "https://localhost:7196"
dotnet user-secrets set "Bootstrap:AdminEmail" "your-admin-email@example.com"
dotnet user-secrets set "Bootstrap:AdminPassword" "your-secure-admin-password"
```

Bật Redis cache (tùy chọn):

```powershell
dotnet user-secrets set "RedisSettings:Enabled" "true"
dotnet user-secrets set "ConnectionStrings:RedisConnection" "localhost:6379,abortConnect=false,connectTimeout=5000,syncTimeout=5000,asyncTimeout=5000,connectRetry=3,keepAlive=60"
```

Chạy migration:

```powershell
cd ..
dotnet ef database update --project Todo.Infrastructure --startup-project Todo.API
```

Chạy API:

```powershell
dotnet run --project Todo.API
```

URL mặc định:

- HTTP API: `http://localhost:5133`
- HTTPS API: `https://localhost:7196`
- Swagger: `https://localhost:7196/swagger`

</details>

<details>
<summary><b>Frontend</b></summary>

```powershell
cd TodoApp.Client
npm install
npm run dev
```

Client mặc định gọi đường dẫn tương đối. Muốn gọi thẳng backend thì tạo `.env` trong `TodoApp.Client`:

```text
VITE_API_BASE_URL=https://localhost:7196
```

Khi chạy Vite, `vite.config.ts` proxy các đường dẫn sau tới `http://localhost:5133`:

- `/authentication`
- `/todo-items`
- `/todo-lists`
- `/reports`
- `/jobs`

</details>

<details>
<summary><b>Cấu hình, admin và email</b></summary>

Không đưa secret thật vào Git.

Các file sau chỉ là mẫu:

- `.env.example`
- `docker-compose.yml.example`
- `nginx/conf.d/todoapp.conf.example`

Tạo file local khi cần:

```powershell
Copy-Item .env.example .env
Copy-Item docker-compose.yml.example docker-compose.yml
Copy-Item nginx/conf.d/todoapp.conf.example nginx/conf.d/todoapp.conf
```

Nơi nên lưu secret:

- Phát triển backend: `dotnet user-secrets`
- Chạy bằng Docker: `.env`
- Server production: biến môi trường hoặc secret manager

> `.env` chỉ được `docker compose` đọc. Chạy `dotnet run` thì dùng `dotnet user-secrets`, kể cả `EmailSettings:*`.

### Bootstrap Admin

Lần đăng nhập đầu bằng email trong `Bootstrap:AdminEmail`, app tự tạo tài khoản `SuperAdmin` với mật khẩu `Bootstrap:AdminPassword`. Đặt hai giá trị này qua `dotnet user-secrets`, hoặc `BOOTSTRAP_ADMIN_EMAIL`/`BOOTSTRAP_ADMIN_PASSWORD` trong `.env`. Không đặt email thì tính năng này tắt.

### Gmail SMTP

Gmail yêu cầu App Password, không dùng mật khẩu thường.

```powershell
dotnet user-secrets set "EmailSettings:SmtpServer" "smtp.gmail.com"
dotnet user-secrets set "EmailSettings:SmtpPort" "587"
dotnet user-secrets set "EmailSettings:SmtpUsername" "your-email@gmail.com"
dotnet user-secrets set "EmailSettings:SmtpPassword" "your-gmail-app-password"
dotnet user-secrets set "EmailSettings:FromEmail" "your-email@gmail.com"
dotnet user-secrets set "EmailSettings:FromName" "TodoApp"
dotnet user-secrets set "EmailSettings:RecipientEmail" "recipient@example.com"
```

</details>

<details>
<summary><b>Build Docker từ mã nguồn</b></summary>

Copy file mẫu:

```powershell
Copy-Item .env.example .env
Copy-Item docker-compose.yml.example docker-compose.yml
```

Sửa `.env` rồi khởi động:

```powershell
docker compose up -d
```

Chỉ chạy Redis để phát triển:

```powershell
docker run -d --name todoapp-redis -p 127.0.0.1:6379:6379 redis:7-alpine redis-server --appendonly yes
```

Lệnh hay dùng:

```powershell
docker compose ps
docker compose logs -f backend
docker compose logs -f redis
docker compose down
```

</details>

### Kiểm thử

```bash
dotnet test TodoApp.Server/src/src.sln
```

Test dùng mock, EF Core InMemory và test server, không cần MySQL hay Redis.

## API


<details>
<summary><b>Danh sách endpoint</b></summary>

#### Authentication

| Method | Route | Description |
| --- | --- | --- |
| `POST` | `/authentication/login` | Login and set auth cookies |
| `POST` | `/authentication/register` | Register a user and send verification OTP |
| `POST` | `/authentication/send-otp` | Send OTP for email verification or password change |
| `POST` | `/authentication/verify-otp` | Verify OTP |
| `POST` | `/authentication/change-password` | Change password after OTP verification |
| `POST` | `/authentication/refresh-token` | Refresh auth cookies |
| `POST` | `/authentication/logout` | Revoke session and clear cookies |

#### Todo Lists

| Method | Route | Description |
| --- | --- | --- |
| `POST` | `/todo-lists/search` | Search todo lists |
| `GET` | `/todo-lists/{id}` | Get list by id |
| `POST` | `/todo-lists` | Create list |
| `PUT` | `/todo-lists` | Update list |
| `DELETE` | `/todo-lists/{id}` | Delete list |

#### Todo Items

| Method | Route | Description |
| --- | --- | --- |
| `POST` | `/todo-items/search` | Search todo items |
| `GET` | `/todo-items/{id}` | Get item by id |
| `POST` | `/todo-items` | Create item |
| `PUT` | `/todo-items` | Update item |
| `DELETE` | `/todo-items/{id}` | Delete item |

#### Reports And Jobs

| Method | Route | Description |
| --- | --- | --- |
| `POST` | `/reports/progress` | Get dashboard progress report |
| `POST` | `/reports/snapshot` | Create daily snapshot, admin only |
| `POST` | `/jobs/trigger/daily-report` | Trigger daily report, admin only |
| `POST` | `/jobs/trigger/weekly-summary` | Trigger weekly summary, admin only |
| `POST` | `/jobs/trigger/task-reminder` | Trigger reminder job, admin only |
| `POST` | `/jobs/pause/{jobName}` | Pause a Quartz job, admin only |
| `POST` | `/jobs/resume/{jobName}` | Resume a Quartz job, admin only |
| `GET` | `/jobs/scheduler/info` | Scheduler info, admin only |

</details>

## License

[MIT](LICENSE.txt) · Built by Rainy.
