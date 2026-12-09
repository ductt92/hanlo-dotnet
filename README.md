# Hán Lộ (.NET) – Học tiếng Trung HSK 3.0: app React + backend ASP.NET Core 8

Web học tiếng Trung *Hán Lộ* gồm **giao diện React giữ nguyên bản gốc** và **backend viết lại bằng ASP.NET Core 8**
thay cho backend Node.js/Go cũ. Backend .NET theo đúng hợp đồng API cũ (đường dẫn, JSON, mã lỗi),
nên app React chạy được mà không sửa dòng nào.

## App làm được gì (React, giữ nguyên)

Lộ trình HSK 3.0 với 340 bài (Nhập môn → Cấp 7–9, 10.263 từ). Mỗi bài có bài giảng, từ mới, ngữ pháp, hội thoại và luyện tập.
Ngoài ra có ôn tập thẻ ghi nhớ (lặp lại ngắt quãng), luyện tập trắc nghiệm, tập viết (hanzi-writer), tra từ, bảng pinyin và Hỏi AI.
Tiến độ lưu trong trình duyệt (khóa `hanlo-v2`). Bấm **Đồng bộ** và nhập mã chung thì tiến độ được đưa lên server,
học trên máy nào cũng tiếp tục được.

Repo này không kèm 1,2 GB audio mp3 và video bài giảng của bản gốc. Không có `audio/index.json` thì app tự dùng
giọng đọc của trình duyệt. Trang Video thì trống.

## Backend .NET làm gì

| API | Việc |
|---|---|
| `GET /api/{node\|go}/sync?key=hanlo-v2` | Trả `{key, data, version, updatedAt}`, chưa có thì `version: 0, data: null` |
| `PUT /api/{node\|go}/sync?key=hanlo-v2` | Body `{data, base}`. Ghi nếu server vẫn ở bản `base` (200, version mới). Máy khác đã ghi trước thì trả **409** kèm bản mới nhất, client gộp ba chiều rồi gửi lại |
| `POST /api/{node\|go}/ai` | Màn Hỏi AI: gọi Gemini bằng khóa giấu trên server. Chỉ nhận đúng dạng hội thoại, tối đa 16 lượt, mỗi đoạn 8.000 ký tự |
| `/api/levels`, `/api/lessons/{id}`, `/api/dict`, `/api/review/*`, `/api/practice`, `/api/auth/*`, `/api/me/*` | REST API mở rộng: nội dung 340 bài nạp vào DB, tài khoản JWT, ôn tập SM-2 tính ở server. **App React hiện chưa gọi các API này**, xem và thử ở Swagger |

- Mọi request sync/AI cần header `X-App-Secret` khớp `Sync:AppSecret`. Mã được so trong thời gian hằng (`CryptographicOperations.FixedTimeEquals`). Sai mã trả `401 {"error": "sai mã đồng bộ"}`, chưa cấu hình mã thì từ chối hết.
- **Khóa lạc quan** bằng một câu `UPDATE … WHERE Key = @key AND Version = @base` (`ExecuteUpdateAsync`). Không khóa dòng mà hai máy ghi cùng lúc cũng không mất dữ liệu. Lần ghi đầu dựa vào khóa chính để phát hiện trùng.
- Mỗi phản hồi có header `X-Backend: dotnet`, nên client biết bản API nào đã trả lời.
- Dữ liệu sync lưu nguyên JSON trong bảng `Docs`. Khóa Gemini riêng của người dùng bị client bỏ ra trước khi gửi.
- Nội dung bài học dùng chung đúng một nguồn với app React: `frontend/app/src/data/lessons*.json`.
- Ba provider: SQLite (mặc định) và PostgreSQL dùng `EnsureCreated`, SQL Server dùng migration (`InitialCreate`, `AddSyncDocs`). Chuỗi kết nối dạng URL `postgresql://…` (Render, Neon) được tự đổi sang dạng Npgsql.

## Cấu trúc

```
frontend/                  npm workspaces
├─ app/                    app React (Vite, React 18, react-router HashRouter), base /hoc-tieng-trung/
└─ packages/sync, ui       @trang/sync (đồng bộ localStorage ↔ /api/sync, gộp ba chiều), @trang/ui
backend/
├─ src/HanLo.Core          Entity + thuật toán SM-2 + xử lý pinyin
├─ src/HanLo.Api           ASP.NET Core: SyncController, AiController, API nội dung/ôn tập, EF Core, JWT
└─ tests/HanLo.Tests       xUnit: hợp đồng sync (401/400/409), SRS, importer, integration test
Dockerfile                 build React → build .NET → 1 image aspnet
docker-compose.yml         app + SQL Server
render.yaml                Render Blueprint: API Hán Lộ + API mini-erp + PostgreSQL
vercel.json, deploy/       Vercel: trang giới thiệu, /hoc-tieng-trung/ (React), /mini-erp/ (Vue, clone từ repo mini-erp-inventory)
```

## Chạy

```bash
cd backend && dotnet run --project src/HanLo.Api        # http://localhost:3001 (cổng app React proxy /api tới)
cd frontend && npm install && npm run dev               # http://localhost:5174/hoc-tieng-trung/
```

Môi trường Development đặt sẵn mã đồng bộ `hanlo-dev`: bấm **Đồng bộ** trên trang chủ app rồi nhập mã đó.
Bật Hỏi AI qua server: `Ai__GeminiApiKey=<khóa> dotnet run …`. Swagger ở http://localhost:3001/swagger.

Docker + SQL Server:

```bash
APP_SECRET=ma-cua-ban docker compose up -d --build      # http://localhost:8090
```

## Deploy (Vercel + Render)

```
Vercel  /                   trang giới thiệu
        /hoc-tieng-trung/   app React          /api/node/*, /api/go/*  →  Render: hanlo-dotnet  →  PostgreSQL
        /mini-erp/          giao diện Vue      /mini-erp/api/*         →  Render: mini-erp-api  (SQLite, seed lại mỗi lần khởi động)
```

Vercel không chạy được .NET, nên Vercel chỉ phục vụ file tĩnh và chuyển tiếp `/api` sang Render (cùng origin, không cần CORS).

1. Render → New → Blueprint → chọn repo này: tạo 2 web service và 1 PostgreSQL theo `render.yaml`.
   Mã đồng bộ (`Sync__AppSecret`) do Render sinh, xem ở service hanlo-dotnet → Environment.
2. Nếu Render đặt tên miền khác `hanlo-dotnet.onrender.com` / `mini-erp-api-zi0d.onrender.com` thì sửa lại trong `vercel.json`.
3. Vercel → Add New Project → chọn repo này (cấu hình đã có trong `vercel.json`).

Gói miễn phí: service Render ngủ sau 15 phút không có request (lần gọi đầu chờ 30–60 giây),
PostgreSQL free của Render hết hạn sau 30 ngày; muốn giữ lâu thì đổi `ConnectionStrings__Postgres` sang Neon.

Test:

```bash
cd backend && dotnet test                                # 38 test
```
