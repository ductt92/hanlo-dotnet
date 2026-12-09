# Hán Lộ (.NET) – Học tiếng Trung theo HSK 3.0

Bản **ASP.NET Core 8 + Vue 3** của web học tiếng Trung *Hán Lộ* (bản gốc viết bằng React, lưu tiến độ trong localStorage).
Bản này đưa toàn bộ **340 bài / 10.263 từ** (Nhập môn → Cấp 7–9) vào cơ sở dữ liệu và **lưu tiến độ học trên máy chủ theo tài khoản**,
nên học trên máy nào cũng tiếp tục được.

## Làm được gì?

| Màn hình | Chức năng |
|---|---|
| **Lộ trình** | Các cấp HSK 3.0 theo giai đoạn Sơ / Trung / Cao cấp, số bài đã xong, bài nên học tiếp, mục tiêu lượt học hôm nay, chuỗi ngày liên tiếp |
| **Nhập môn** | 4 thanh điệu (vẽ đường cong âm), thanh mẫu, bảng 401 âm tiết pinyin (bấm để nghe), 8 nét cơ bản |
| **Bài học** | 5 phần: *Bài giảng* (mục tiêu, lời giảng, mẹo), *Từ mới* (pinyin, Hán Việt, nghĩa, câu ví dụ), *Ngữ pháp* (công thức tô phần then chốt, ví dụ), *Hội thoại*, *Luyện tập*. Bật/tắt pinyin và nghĩa. Đánh dấu xong từng phần |
| **Ôn tập** | Thẻ ghi nhớ với lịch ôn ngắt quãng **SM-2** (Quên / Khó / Nhớ / Dễ, hiện trước khoảng chờ của từng mức). Phím tắt Space, 1–4 |
| **Luyện tập** | Trắc nghiệm sinh từ server: xem chữ chọn nghĩa, xem nghĩa chọn chữ, chọn pinyin, nghe chọn chữ. Phương án nhiễu lấy cùng cấp |
| **Tra từ** | Tra bằng chữ Hán, pinyin có hoặc không dấu (`nihao`, `nǐ hǎo`), nghĩa tiếng Việt hay âm Hán Việt; kết quả khớp đúng đứng đầu |
| **Tập viết** | Xem thứ tự nét và tự viết từng nét (hanzi-writer), báo nét sai |

Phát âm dùng giọng đọc có sẵn của trình duyệt (Web Speech API). Bản này không kèm video bài giảng, lớp học trực tiếp, phần hỏi AI
và 1,2 GB file mp3 của bản gốc.

## Kiến trúc

```
data/                    lessons*.json, pinyin.json (giữ nguyên định dạng của bản React)
backend/
├─ src/HanLo.Core        Entity (Level, Lesson, Word, GrammarPoint, Dialog, ReviewCard, LessonProgress, StudyDay)
│                        + thuật toán ôn tập Srs (SM-2) + PinyinText (bỏ dấu để tra)
├─ src/HanLo.Api         ASP.NET Core Web API: EF Core (SQLite / SQL Server), ContentImporter (JSON → DB),
│                        JWT, controllers, IExceptionHandler → ProblemDetails; phục vụ luôn bản build Vue (wwwroot)
└─ tests/HanLo.Tests     xUnit: SRS, pinyin, chuỗi ngày, importer, integration test qua WebApplicationFactory
frontend/                Vue 3 + TypeScript + Vite + Pinia + Vue Router + hanzi-writer
Dockerfile               1 image: build Vue → build .NET → aspnet runtime
docker-compose.yml       app + SQL Server
```

### Điểm kỹ thuật

- **Nạp nội dung lần đầu**: `ContentImporter` đọc 10 file JSON (≈9 MB), lưu theo từng cấp (`AutoDetectChanges` tắt, `ChangeTracker.Clear()` sau mỗi cấp). Mất khoảng 2 giây trên SQLite, 6 giây trên SQL Server.
- **Cột JSON của EF Core 8**: mục tiêu bài, lời giảng, công thức ngữ pháp, câu ví dụ, lời hội thoại luôn được đọc cùng bài nên lưu dạng JSON (`OwnsOne/OwnsMany(...).ToJson()`, primitive collection), không tách thành nhiều bảng.
- **Index cho tra từ**: `Hanzi`, `PinyinPlain` (pinyin bỏ dấu, viết liền) để tra theo tiền tố; thẻ ôn tập có index `(UserId, Due)` cho câu "thẻ đến hạn".
- **SM-2 giữ đúng công thức bản React**, có unit test. Ví dụ đáng nhớ: `Math.Round` của .NET mặc định làm tròn kiểu ngân hàng (6.25 → 6.2), còn JS làm tròn 6.25 → 6.3, nên phải dùng `MidpointRounding.AwayFromZero`.
- **"Hôm nay" theo giờ Việt Nam** (`IClock`) cho mục tiêu ngày và chuỗi ngày, tách interface để test.
- **2 provider**: SQLite (mặc định, chạy ngay) dùng `EnsureCreated`; SQL Server dùng migration `InitialCreate`. Mọi `DateTime` đọc ra đều là UTC.
- **Nội dung xem được không cần đăng nhập**; tiến độ, ôn tập, kết quả luyện tập cần JWT.

## Chạy

### Nhanh nhất (SQLite, không cần cài DB)

```bash
cd backend && dotnet run --project src/HanLo.Api --urls http://localhost:5090
cd frontend && npm install && npm run dev      # http://localhost:5175 (proxy /api → 5090)
```

Swagger: http://localhost:5090/swagger

### Docker + SQL Server

```bash
docker compose up -d --build                   # http://localhost:8090
```

Hoặc chỉ 1 container dùng SQLite: `docker build -t hanlo . && docker run -p 8090:8080 hanlo`.

### Test

```bash
cd backend && dotnet test                      # 32 test
```

## API

| Nhóm | Endpoint |
|---|---|
| Tài khoản | `POST /api/auth/register`, `POST /api/auth/login`, `GET /api/me/summary`, `PUT /api/me/settings`, `POST /api/me/intro-done` |
| Nội dung | `GET /api/levels`, `GET /api/levels/{n}`, `GET /api/lessons/{id}`, `GET /api/pinyin` |
| Tiến độ | `POST /api/lessons/{id}/parts/{0-4}` |
| Ôn tập | `GET /api/review/queue`, `POST /api/review/{wordId}` (`{"rating":"Good"}`), `POST /api/review/cards`, `DELETE /api/review/{wordId}`, `GET /api/review/stats` |
| Luyện tập | `GET /api/practice?lessonId=…` hoặc `?level=…`, `POST /api/practice/result` |
| Tra từ | `GET /api/dict?q=…&level=…&page=…` |

## Nguồn nội dung

Nội dung bài học lấy từ bản React của Hán Lộ: Cấp 1–2 theo giáo trình 新HSK教程, Cấp 3 trở lên theo chuẩn
《国际中文教育中文水平等级标准》 GF0025-2021 (danh sách từ, ngữ pháp số hóa từ repo [ivankra/hsk30](https://github.com/ivankra/hsk30), MIT).
