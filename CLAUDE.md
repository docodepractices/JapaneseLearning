# CLAUDE.md

App học tiếng Nhật cá nhân (luyện đề JLPT + flashcard). Người dùng giao tiếp bằng **tiếng Việt**; UI, comment code và thông báo lỗi API đều viết tiếng Việt.

## Quyết định đã chốt (đừng hỏi lại)
- Dùng cá nhân, **không có đăng nhập**. Trang Quản lý đề (`/admin`) không bảo vệ.
- Đề JLPT N5–N1 do admin nhập qua JSON (`POST /api/admin/exams/import`). Từ vựng **gắn sẵn vào câu hỏi** trong JSON.
- Flashcard ôn theo **SM-2**, 4 mức Again/Hard/Good/Easy.
- Tìm kiếm tiếng Việt **không dấu**.
- Sau khi nộp đề **bắt buộc sửa câu sai** tới khi đúng hết; điểm vẫn tính theo lần làm đầu.
- **Ôn câu sai theo lịch sử**: câu từng sai, sai nhiều ra trước; rời danh sách khi đúng 2 lần liên tiếp.
- **Không** hiện furigana/hiragana trên đề thi. Mặt sau flashcard: từ có Kanji → kana, romaji, Hán Việt, nghĩa; từ chỉ có kana → nghĩa là chính; katakana ngoại lai → thêm từ gốc (`origin`, mặc định tiếng Anh).
- Chưa làm phần nghe (聴解). Đề mẫu: mới có 1 đề N5 (11 câu), sẽ thêm sau.

## Chạy
```bash
docker compose up -d                                                         # Postgres 17, cổng host 5433
cd backend && dotnet run --project src/JapaneseLearning.Api --launch-profile http   # :5074, Scalar ở /scalar
cd frontend && npm run dev                                                   # :5173, proxy /api → :5074
```
- Dev tự chạy migration + seed (`Database:MigrateOnStartup`). Seed chỉ nhập `Data/Seed/*.json` khi DB chưa có đề nào.
- Test: `cd backend && dotnet test`. Frontend: `npx tsc -b`, `npx oxlint`, `npx vite build`.
- Migration: `cd backend && dotnet ef migrations add <Tên> -p src/JapaneseLearning.Api` (dotnet-ef là local tool).
- Xoá sạch DB dev: `dotnet ef database drop -p src/JapaneseLearning.Api` (lần chạy sau tự tạo lại).
- Môi trường Windows; Bash là Git Bash (curl làm hỏng query Unicode → dùng PowerShell `Invoke-RestMethod` khi test tiếng Nhật/Việt). Không có Python, không có `gh`.

## Backend (`backend/`, .NET 10, EF Core 10 + Npgsql)
Cấu trúc theo feature: `src/JapaneseLearning.Api/{Domain,Data,Common,Features/*}`.
- `Domain/`: Exam, Question (+QuestionOption, many-to-many Vocabulary qua bảng `QuestionVocabularies`), Vocabulary, Flashcard (+ReviewLog), ExamAttempt (+AttemptAnswer, RetryAnswer), PracticeAnswer.
- `Features/Exams`: ExamsController, AttemptsController (làm đề → nộp → `mistakes` sửa câu sai). Đáp án khi sửa câu sai xáo theo seed cố định.
- `Features/Practice`: ôn câu sai theo lịch sử. `WeaknessTracker` (thuần, có test) gom sự kiện từ AttemptAnswer (chỉ lượt đã nộp), câu bỏ trống (tính sai tại `CompletedAt`), RetryAnswer, PracticeAnswer.
- `Features/Flashcards`: `Sm2Scheduler` (thuần, có test), stats theo `tzOffsetMinutes`.
- `Features/Vocabularies`: CRUD + tìm kiếm. `Vocabulary.SearchText` = romaji + Hán Việt + nghĩa + origin đã bỏ dấu, tự cập nhật trong `AppDbContext.SaveChanges*`.
- `Features/Admin`: import/export đề JSON; từ vựng upsert theo (Term, Reading), trường null giữ giá trị cũ.

Quy ước:
- Enum lưu dạng string trong DB và JSON (`JsonStringEnumConverter`).
- Lỗi trả ProblemDetails: dùng `Problem("...", statusCode: 409)`, **không** dùng `Conflict(Problem(...))`.
- Thuộc tính validation trên positional record đặt trên **tham số** (`[Range(1, int.MaxValue)] int X`), không dùng `[property: ...]` (MVC ném 500).
- Dùng `TimeProvider` để lấy giờ, không gọi `DateTime.UtcNow` trực tiếp.
- **Không** dùng extension `unaccent` của Postgres: nó bỏ dấu ゛ của kana (が→か). Bỏ dấu bằng `Common/TextNormalizer` trong C#.
- EF: không lọc trên thuộc tính của record đã `Select` (không dịch được sang SQL) — lọc trước khi project.
- Nội dung câu hỏi: phần gạch chân viết `__như thế này__`.

## Frontend (`frontend/`, Vite + React 19 + TS + Tailwind 4)
- React Router 8 (`createBrowserRouter` từ `react-router`, `RouterProvider` từ `react-router/dom`), TanStack Query 5, oxlint.
- TS bật `erasableSyntaxOnly` → **không dùng `enum`**, dùng union string.
- `src/api/`: `types.ts` (khớp DTO backend), `client.ts`, `hooks.ts` (query keys trong `keys`).
- `src/components/`: `ui.tsx` (Button, Card có `tone`, Badge…), `QuestionView` (phím 1–4), `VocabularyPanel` (nút "+ Ghi nhớ"), `RichText` (`__x__` → gạch chân), `Layout`.
- `src/pages/`: Home, ExamList, ExamDetail, Attempt, Result, Mistakes, Practice, FlashcardReview, FlashcardList, Admin.
- Thiết kế: nền giấy `#faf8f4`, mực `#1c1a17`, màu nhấn đỏ son `shu` (`#c2410c`); font Be Vietnam Pro + Noto Sans JP. Text tiếng Nhật đặt `lang="ja"`.
- Khi thêm DTO/trường mới ở backend, nhớ cập nhật `types.ts`, `AttemptMappings.ToVocabularyDto`, `FlashcardDto.Projection`, export trong `ExamImportService`.

## Ý tưởng còn để ngỏ
- Thêm đề mẫu N5/N4 (người dùng sẽ bổ sung sau).
- Phần nghe (聴解).
