# CLAUDE.md

App học tiếng Nhật cá nhân (luyện đề JLPT + flashcard). Người dùng giao tiếp bằng **tiếng Việt**; UI, comment code và thông báo lỗi API đều viết tiếng Việt.

## Quyết định đã chốt (đừng hỏi lại)
- Dùng cá nhân, **không có đăng nhập**. Trang Quản lý đề (`/admin`) không bảo vệ.
- Người dùng đang ở trình độ **N3**, mục tiêu thi **N2**, đồng thời ôn từ vựng/ngữ pháp N4–N3 → sẽ cần rất nhiều đề.
- Mỗi đề có **mã `Nx-xxxx`** (vd `N2-0001`): cấp độ + số thứ tự 4 chữ số riêng cho từng cấp, backend tự cấp khi nhập (`Exam.Number`, `Exam.Code`). Mã hiển thị bằng component `ExamCode` ở mọi nơi có đề.
- Chọn đề theo tab N5–N1 (`components/ExamPicker.tsx`, `lib/exams.ts`); tab mặc định **N2**, nhớ lựa chọn trong localStorage. Trang Tổng quan gợi ý tối đa 8 đề theo thứ tự: đang làm dở → chưa làm → đã làm. Đề JLPT do **Claude soạn** theo yêu cầu, nhập qua JSON (`POST /api/admin/exams/import`).
  Đề mới chỉ gồm câu hỏi + giải thích, **không** gắn `vocabularies` (trường này vẫn được hỗ trợ, đề N5 mẫu còn dùng).
- Từ vựng flashcard đến từ **từ mới người dùng tự ghi** khi làm đề (xem quy trình bên dưới), không gợi ý sẵn.
- Flashcard ôn theo **SM-2**, 4 mức Again/Hard/Good/Easy.
- Tìm kiếm tiếng Việt **không dấu**.
- Sau khi nộp đề **bắt buộc sửa câu sai** tới khi đúng hết; điểm vẫn tính theo lần làm đầu.
  Lịch sử làm bài (Tổng quan + trang đề, component `AttemptHistoryItem`) hiện % = (đúng lần đầu + đã sửa) / tổng; bấm vào → sửa câu sai; đủ thì hiện "100% ✓". Không có thẻ nhắc "còn câu sai chưa sửa" riêng.
- **Ôn câu sai theo lịch sử** (`/practice`): đã **ẩn khỏi giao diện** theo yêu cầu (không có trên menu và trang Tổng quan); backend + trang vẫn giữ, đừng thêm lại lối vào nếu người dùng không yêu cầu.
- **Không** hiện furigana/hiragana trên đề thi. Mặt sau flashcard: từ có Kanji → kana, romaji, Hán Việt, nghĩa; từ chỉ có kana → nghĩa là chính; katakana ngoại lai → thêm từ gốc (`origin`, mặc định tiếng Anh).
- Chưa làm phần nghe (聴解). Đề mẫu: mới có 1 đề N5 (11 câu), sẽ thêm sau.

## Quy trình khi người dùng nhờ qua chat

### Thêm từ mới vào flashcard
Người dùng ghi từ trong lúc làm đề (bôi đen hoặc gõ vào ô "Từ mới" dưới câu hỏi), rồi bấm "Copy … gửi Claude"
ở trang `/words` hoặc trang kết quả. Đoạn dán vào chat có dạng:
```
Thêm các từ mới sau vào flashcard (POST /api/vocabularies/import, kèm noteId):
1. 慎重 (noteId 12) — N3 câu 4: 彼は何事にも慎重だ。
```
Việc cần làm:
1. Soạn đủ thông tin cho mỗi từ, **theo nghĩa trong câu ngữ cảnh**:
   - Bắt buộc: `term` (dạng từ điển; nếu người dùng ghi kana của một từ có Kanji thì dùng dạng Kanji), `reading` (kana), `meaning` (tiếng Việt).
   - Thêm: `romaji`, `hanViet` (VIẾT HOA, chỉ khi có Kanji), `wordType`, `level`, `example`/`exampleReading`/`exampleMeaning`.
   - Katakana ngoại lai: thêm `origin` (vd `"coffee"`; không phải tiếng Anh thì ghi `"Arbeit (tiếng Đức)"`).
   - Mỗi item kèm `noteId` lấy từ danh sách.
2. Kiểm tra backend đang chạy (`GET http://localhost:5074/api/exams`); nếu không chạy thì khởi động (xem "Chạy").
3. Gọi `POST http://localhost:5074/api/vocabularies/import` với body `{ "items": [ … ] }`.
   Gửi bằng PowerShell `Invoke-RestMethod`, body mã hoá UTF-8: `-Body ([Text.Encoding]::UTF8.GetBytes($json))`, `-ContentType 'application/json; charset=utf-8'`.
   - Từ đã có (trùng Term + Reading) được cập nhật, không tạo trùng.
   - Từ được thêm thẳng vào flashcard, đến hạn ôn ngay.
   - Ghi chú khớp noteId (hoặc khớp chữ với Term/Reading) được đánh dấu đã xử lý.
4. Báo lại bảng các từ đã thêm (từ, kana, nghĩa).

Không gọi được API thì đưa JSON cho người dùng dán vào ô "Nhập từ vựng bằng JSON" ở trang `/words`.

### Soạn đề mới
- Định dạng: xem `backend/src/JapaneseLearning.Api/Data/Seed/n5-sample-01.json`, bỏ phần `vocabularies`.
  - `section`: Kanji | Vocabulary | Grammar | Reading. Đoạn văn đọc hiểu đặt trong `passage`.
  - Phần gạch chân viết `__như thế này__`.
  - Mỗi câu phải có đúng 1 đáp án `isCorrect: true`.
  - `explanation` giải thích vì sao đúng; `options[].explanation` giải thích vì sao từng đáp án sai.
- Viết sát dạng đề JLPT thật của cấp tương ứng. Lời giải thích bằng tiếng Việt.
- `title` ngắn gọn, **không lặp lại cấp độ hay mã đề** (mã đã hiện cạnh tên), vd "Ngữ pháp tổng hợp 3", "Đọc hiểu đoạn ngắn 1". Mã đề do backend tự cấp, không đặt trong JSON.
- Nhập bằng `POST /api/admin/exams/import` (PowerShell, UTF-8 như trên). Nên lưu thêm một bản JSON vào `backend/src/JapaneseLearning.Api/Data/Seed/` để không mất khi xoá DB (seed chỉ chạy khi DB chưa có đề nào).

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
- `Features/Admin`: import/export đề JSON.
- `Features/Vocabularies/VocabularyUpserter`: upsert từ vựng theo (Term, Reading), trường null giữ giá trị cũ (dùng chung cho nhập đề và nhập từ).
- `Features/NewWords`: `WordNote` (từ ghi trong lúc làm đề, gắn câu hỏi + lượt làm) và `POST api/vocabularies/import`.

Quy ước:
- Enum lưu dạng string trong DB và JSON (`JsonStringEnumConverter`).
- Lỗi trả ProblemDetails: dùng `Problem("...", statusCode: 409)`, **không** dùng `Conflict(Problem(...))`.
- Thuộc tính validation trên positional record đặt trên **tham số** (`[Range(1, int.MaxValue)] int X`), không dùng `[property: ...]` (MVC ném 500).
- Dùng `TimeProvider` để lấy giờ, không gọi `DateTime.UtcNow` trực tiếp.
- **Không** dùng extension `unaccent` của Postgres: nó bỏ dấu ゛ của kana (が→か). Bỏ dấu bằng `Common/TextNormalizer` trong C#.
- EF: không lọc trên thuộc tính của record đã `Select` (không dịch được sang SQL) — lọc trước khi project.
- Nội dung câu hỏi: phần gạch chân viết `__như thế này__`.
- Gói EF Core: `Microsoft.EntityFrameworkCore.Relational` được ghim cùng bản với `EF Core Design` (10.0.16); khi nâng cấp EF thì nâng cả hai, nếu không project test sẽ cảnh báo xung đột phiên bản.
- Repo lưu xuống dòng LF (`.gitattributes`). File migration do `dotnet ef` sinh ra có CRLF, nên sửa bằng Edit thay vì `perl`/`sed` theo nhiều dòng.

## Frontend (`frontend/`, Vite + React 19 + TS + Tailwind 4)
- React Router 8 (`createBrowserRouter` từ `react-router`, `RouterProvider` từ `react-router/dom`), TanStack Query 5, oxlint.
- TS bật `erasableSyntaxOnly` → **không dùng `enum`**, dùng union string.
- `src/api/`: `types.ts` (khớp DTO backend), `client.ts`, `hooks.ts` (query keys trong `keys`).
- `src/components/`: `ui.tsx` (Button, Card có `tone`, Badge…), `QuestionView` (phím 1–4), `VocabularyPanel` (nút "+ Ghi nhớ"), `NewWordsBox` (ô ghi từ mới, bôi đen để thêm nhanh; Esc thoát ô nhập), `RichText` (`__x__` → gạch chân), `Layout`.
- `src/pages/`: Home, ExamList, ExamDetail, Attempt, Result, Mistakes, Practice, Words, FlashcardReview, FlashcardList, Admin.
- Thiết kế: nền giấy `#faf8f4`, mực `#1c1a17`, màu nhấn đỏ son `shu` (`#c2410c`); font Be Vietnam Pro + Noto Sans JP. Text tiếng Nhật đặt `lang="ja"`.
- Khi thêm DTO/trường mới ở backend, nhớ cập nhật `types.ts`, `AttemptMappings.ToVocabularyDto`, `FlashcardDto.Projection`, export trong `ExamImportService`.

## Ý tưởng còn để ngỏ
- Thêm đề mẫu N5/N4 (người dùng sẽ bổ sung sau).
- Phần nghe (聴解).
