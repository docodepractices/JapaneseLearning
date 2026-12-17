# CLAUDE.md

App học tiếng Nhật cá nhân (luyện đề JLPT + flashcard). Người dùng giao tiếp bằng **tiếng Việt**; UI, comment code và thông báo lỗi API đều viết tiếng Việt.

## Quyết định đã chốt (đừng hỏi lại)
- Dùng cá nhân, **không có đăng nhập**. Trang Quản lý đề (`/admin`) không bảo vệ.
- Người dùng đang ở trình độ **N3**, mục tiêu thi **N2**, đồng thời ôn từ vựng/ngữ pháp N4–N3 → sẽ cần rất nhiều đề.
- Mỗi đề có **mã `Nx-xxxx`** (vd `N2-0001`): cấp độ + số thứ tự 4 chữ số riêng cho từng cấp, ghi trong file JSON ở `content/` (dán đề không có mã qua trang Quản lý thì backend tự cấp số tiếp theo) (`Exam.Number`, `Exam.Code`). Mã hiển thị bằng component `ExamCode` ở mọi nơi có đề.
- Chọn đề theo tab N5–N1 (`components/ExamPicker.tsx`, `lib/exams.ts`); tab mặc định **N2**, nhớ lựa chọn trong localStorage. Trang Tổng quan gợi ý tối đa 8 đề theo thứ tự: đang làm dở → chưa làm → đã làm.
- Đề JLPT do **Claude soạn** hoặc **chuyển từ nguồn người dùng tìm được** thành JSON, lưu trong `content/exams/` (xem quy trình).
  Đề mới chỉ gồm câu hỏi + giải thích, **không** gắn `vocabularies` (trường này vẫn được hỗ trợ, đề N5 mẫu còn dùng).
- Từ vựng flashcard đến từ **từ người dùng tự copy** trong đề rồi gửi qua chat (xem quy trình bên dưới), không gợi ý sẵn.
  Đã **bỏ** tab "Từ mới" và ô ghi từ/nút "Copy … gửi Claude" khi làm đề (`/words` chuyển hướng về `/flashcards`); ô "Thêm từ bằng JSON" nằm cuối trang Flashcard.
  Backend `WordNote`/`api/word-notes` vẫn giữ nhưng giao diện không dùng nữa.
- **Mọi chữ trên trang đều phải bôi đen/copy được, kể cả khi bị khoá** (người dùng copy từ trong đề gửi Claude).
  Nội dung bấm được (đáp án, ô chữ ghép câu, thẻ flashcard) dùng `Pressable` trong `ui.tsx` thay vì `<button>`; không dùng `select-none`.
- Flashcard **không** chia mức/lịch ôn (đã bỏ SM-2): chỉ có **Chưa nhớ** (giữ thẻ, `ForgotCount` + 1, xuống cuối hàng) và **Đã nhớ** (xoá thẻ khỏi DB).
  Mọi thẻ còn lại luôn ôn được; mỗi phiên hiện mỗi thẻ một lần. Xoá thẻ nhưng **giữ `Vocabulary`**, để đồng bộ `content/` không tạo lại thẻ (đồng bộ chỉ tạo thẻ cho từ mới); nhập lại từ qua `POST /api/vocabularies/import` thì thẻ được tạo lại.
- Tìm kiếm tiếng Việt **không dấu**.
- Sau khi nộp đề **bắt buộc sửa câu sai** tới khi đúng hết; điểm vẫn tính theo lần làm đầu.
  Lịch sử làm bài (Tổng quan + trang đề, component `AttemptHistoryItem`) hiện % = (đúng lần đầu + đã sửa) / tổng; bấm vào → sửa câu sai; đủ thì hiện "100% ✓". Không có thẻ nhắc "còn câu sai chưa sửa" riêng.
- **Ôn câu sai theo lịch sử** (`/practice`): đã **ẩn khỏi giao diện** theo yêu cầu (không có trên menu và trang Tổng quan); backend + trang vẫn giữ, đừng thêm lại lối vào nếu người dùng không yêu cầu.
- **Không** hiện furigana/hiragana trên đề thi. Mặt sau flashcard: từ có Kanji → kana, romaji, Hán Việt, nghĩa; từ chỉ có kana → nghĩa là chính; katakana ngoại lai → thêm từ gốc (`origin`, mặc định tiếng Anh).
- **Ghép câu** (`/sentences`, tab "Ghép câu"): bấm ô chữ theo thứ tự tạo câu tiếng Nhật. Bấm sai → ô rung đỏ, báo sai, tính 1 lỗi, chọn tiếp; gợi ý ô tiếp theo cũng tính 1 lỗi.
  - **Chơi theo bộ** (mã `Nx-Knn`, như đề thi) để không làm đi làm lại: danh sách hiện Chưa làm / Làm tiếp x/y / Xong (số câu không sai, còn sai); trong bộ: làm tiếp câu chưa chơi, ôn câu lần gần nhất còn sai, làm lại cả bộ.
  - Mỗi bộ trong danh sách có **nút xoá** (thùng rác, popup xác nhận `ConfirmDialog` trong `ui.tsx`): xoá bộ, kết quả chơi **và file JSON** trong `content/` (khôi phục bằng git).
  - Hai trọng tâm người dùng yêu cầu: **giao tiếp** (bộ G: ghép câu đáp cho câu của người kia, chú ý văn phong thân mật/lịch sự/kính ngữ) và **JLPT 文の文法2 ★** (bộ J: đúng dạng đề, 4 ô, một ô ★, nghĩa ẩn). Ngoài ra bộ M (mẫu câu) là các câu soạn trước khi chia bộ.
  - **Bộ ôn phỏng vấn** (câu trả lời PV theo CV của người dùng, vd `N3-G16`…`N3-G29`): tên file **bắt buộc có `-pv-`** (vd `N3-G30-pv-cau-hoi-cv.json`). `.gitignore` bỏ qua `content/sentences/**/*-pv-*.json` vì chứa thông tin cá nhân — **không bao giờ commit/đẩy các file này lên git**. Các file này chỉ có ở máy, xoá bằng nút thùng rác thì **không khôi phục được bằng git**.
  - Độ khó (Dễ/Vừa/Khó) **do Claude đánh giá cho từng bộ**, không chỉ theo độ dài mà chủ yếu theo ngữ pháp dùng trong đề thi và văn phong (xem `content/README.md`). Cấp mặc định **N3**.
- **Ngữ pháp** (`/grammar`, tab "Ngữ pháp"): tra cứu theo cấp độ, đọc thẳng từ `content/grammar/Nx.json` (không lưu DB).
  N3 gồm 62 mẫu theo thứ tự sách VTI Mirai của người dùng (`D:\docs\n3nguphap`), mã `N3-01`…`N3-62`; đã sửa lỗi của sách.
  Mỗi mẫu **ngắn gọn**: nghĩa, cách nối, 1–2 ví dụ ngắn mỗi cách dùng (phần ngữ pháp gạch chân `__…__`), lưu ý 1–2 câu. Có tìm kiếm không dấu, lọc theo nhóm, mục lục.
  Người dùng sẽ nhờ **soạn đề / bộ ghép câu dựa trên các mẫu này**: ghi mã mẫu (vd `N3-22`) vào `explanation`/`note`, trường `grammar` của câu ghép ghi đúng `pattern`.
- Chưa làm phần nghe (聴解). Đề mẫu: mới có 1 đề N5 (11 câu), sẽ thêm sau.

## Quy trình khi người dùng nhờ qua chat

**Thư mục `content/` là nơi lưu gốc của mọi đề và từ vựng** (xem `content/README.md`). Database chỉ là bản dựng lại
từ đó: backend tự đồng bộ khi khởi động; muốn đồng bộ ngay thì gọi `POST /api/admin/content/sync` (hoặc nút ở trang
Quản lý đề). Mọi đề và từ Claude tạo ra **phải được lưu thành file trong `content/`**, không nhập thẳng vào API.

Gọi API bằng PowerShell `Invoke-RestMethod`; body có tiếng Nhật thì mã hoá UTF-8:
`-Body ([Text.Encoding]::UTF8.GetBytes($json)) -ContentType 'application/json; charset=utf-8'`.
Trước khi gọi, kiểm tra backend đang chạy (`GET http://localhost:5074/api/exams`); không chạy thì khởi động (xem "Chạy").

### Soạn đề mới / chuyển đề từ nguồn khác sang JSON
Người dùng có thể nhờ soạn đề, hoặc gửi đề tìm được ở nơi khác (văn bản, ảnh, PDF) để chuyển thành JSON.
1. Tìm mã đề tiếp theo của cấp đó. Có hai dải số:
   - Đề tự soạn / đề luyện: đếm **lên** từ `0001`, lấy số lớn nhất **dưới 9000** trong `content/exams/Nx/` cộng 1 (vd đã có `N2-0003-*` thì dùng `N2-0004`).
   - **Đề thi thật JLPT**: đếm **xuống** từ `9999` (đề thật đầu tiên `N3-9999`, đề sau `N3-9998`…); tên file kèm kỳ thi, vd `N3-9999-de-thi-that-12-2023.json`.
     Đáp án do Claude tự giải; người dùng có đáp án chính thức để kiểm tra khả năng giải đề của AI.
2. Tạo file `content/exams/Nx/Nx-xxxx-ten-ngan.json` (tên ngắn không dấu, vd `N2-0004-ngu-phap.json`). Định dạng: xem `content/README.md` và các đề có sẵn.
   - Bắt buộc có `code`, phải khớp tên file và thư mục cấp độ.
   - `title` ngắn, **không lặp lại cấp độ hay mã đề** (vd "Ngữ pháp tổng hợp 3"). Không cần `vocabularies`.
   - `section`: Kanji | Vocabulary | Grammar | Reading; đoạn đọc hiểu đặt trong `passage` (lặp lại ở mỗi câu của đoạn đó); phần gạch chân viết `__như thế này__`.
   - Mỗi câu đúng 1 đáp án `isCorrect: true`, vị trí đáp án đúng phân bố đều, không dồn vào một vị trí.
   - `explanation` (tiếng Việt) giải thích vì sao đúng: nghĩa, cấu trúc, mẹo nhận biết; `options[].explanation` giải thích vì sao từng đáp án sai.
   - Đề tự soạn: viết sát dạng đề JLPT thật của cấp đó; mỗi câu chỉ có một đáp án hợp lý duy nhất.
   - Đề chuyển từ nguồn khác: giữ nguyên câu hỏi và đáp án gốc; nếu nguồn không có giải thích thì tự viết. Ghi nguồn vào `description`.
3. Chạy `cd backend && dotnet test`: `ContentFilesTests` kiểm tra định dạng, mã đề, tên file.
4. Gọi `POST /api/admin/content/sync` và kiểm tra `examsImported` có mã mới, `errors` rỗng.
5. Muốn sửa một đề đã nhập: sửa file, nhờ người dùng xoá đề đó trong app (mất lịch sử làm đề đó), rồi đồng bộ lại.

### Soạn câu cho trò Ghép câu
1. Tạo file bộ mới `content/sentences/Nx/Nx-Knn-ten-ngan.json` (định dạng, loại G/J/M, tiêu chí độ khó: `content/README.md`); số thứ tự = số lớn nhất của cùng cấp + loại cộng 1. Mỗi bộ ~10 câu. Không thêm câu vào bộ người dùng đã làm xong — tạo bộ mới.
   - Bộ G: `context` là câu tự nhiên của người kia (có ghi vai: 課長：, 客：, A：), câu đáp đúng văn phong; ô nhiễu nhắm vào lỗi văn phong/kính ngữ.
   - Bộ J: viết sát đề thật — 4 ô chỉ xếp được **một** thứ tự đúng (kiểm tra kỹ trạng từ, chủ ngữ có thể đảo chỗ không), `star` rải đều 0–3, `note` nêu mẹo tìm thứ tự.
2. Câu phải tự nhiên, chỉ có một nghĩa khớp với `meaning`. Chia ô theo cụm (文節), trợ từ dính vào từ trước.
   **Liệt kê đủ `alternatives`** cho mọi thứ tự khác cũng tự nhiên (vd đảo chủ đề/thời gian); câu quá tự do trật tự thì chọn câu khác.
   `distractors` (0–2 ô): dạng sai ngữ pháp hoặc mẫu dễ nhầm (おかげで↔せいで), không được là cách nói cũng đúng nghĩa.
   Có `reading`, `grammar`, `note` (tiếng Việt, giải thích mẫu ngữ pháp và vì sao ô nhiễu sai).
3. `cd backend && dotnet test`, rồi `POST /api/admin/content/sync` và kiểm tra `sentences` + `errors` rỗng.

### Thêm từ mới vào flashcard
Người dùng copy thẳng từ/câu trong đề (có thể kèm mã đề, số câu) rồi dán vào chat, không theo định dạng cố định.
1. Soạn đủ thông tin cho mỗi từ, **theo nghĩa trong câu ngữ cảnh**:
   - Bắt buộc: `term` (dạng từ điển; nếu người dùng ghi kana của một từ có Kanji thì dùng dạng Kanji), `reading` (kana), `meaning` (tiếng Việt).
   - Nên có: `romaji`, `hanViet` (VIẾT HOA, chỉ khi có Kanji), `wordType`, `level`, `example`/`exampleReading`/`exampleMeaning`.
   - Katakana ngoại lai: thêm `origin` (vd `"coffee"`; không phải tiếng Anh thì ghi `"Arbeit (tiếng Đức)"`).
2. Lưu file `content/vocabularies/YYYY-MM-DD-mo-ta.json` (vd `2026-12-20-n2-0003.json`), dạng `{ "items": [ … ] }`.
3. Gọi `POST /api/vocabularies/import` với cùng nội dung (hoặc `POST /api/admin/content/sync`) để từ vào flashcard.
4. Báo lại bảng các từ đã thêm (từ, kana, nghĩa).

Không gọi được API thì đưa JSON cho người dùng dán vào ô "Thêm từ bằng JSON" cuối trang `/flashcards` (file trong `content/` vẫn phải lưu).

## Chạy
```bash
docker compose up -d                                                         # Postgres 17, cổng host 5433
cd backend && dotnet run --project src/JapaneseLearning.Api --launch-profile http   # :5074, Scalar ở /scalar
cd frontend && npm run dev                                                   # :5173, proxy /api → :5074
```
- Dev tự chạy migration và đồng bộ thư mục `content/` (`Database:MigrateOnStartup`, `Content:Path`).
- Test: `cd backend && dotnet test`. Frontend: `npx tsc -b`, `npx oxlint`, `npx vite build`.
- Migration: `cd backend && dotnet ef migrations add <Tên> -p src/JapaneseLearning.Api` (dotnet-ef là local tool).
- Xoá sạch DB dev: `dotnet ef database drop -f -p src/JapaneseLearning.Api`. Lần chạy sau tự tạo lại và nạp lại toàn bộ `content/`, nhưng mất lịch sử làm bài và tiến độ SRS.
- Môi trường Windows; Bash là Git Bash (curl làm hỏng query Unicode → dùng PowerShell `Invoke-RestMethod` khi test tiếng Nhật/Việt). Không có Python, không có `gh`.
- Server dev của Vite đôi khi không nhận thay đổi khi sửa file bằng `sed -i`/`perl -pi` (vẫn phục vụ bản cũ dù `tsc` báo đúng). Nên sửa file frontend bằng Edit; gặp lỗi lạ trên trình duyệt thì khởi động lại `npm run dev`.

## Backend (`backend/`, .NET 10, EF Core 10 + Npgsql)
Cấu trúc theo feature: `src/JapaneseLearning.Api/{Domain,Data,Common,Features/*}`.
- `Domain/`: Exam, Question (+QuestionOption, many-to-many Vocabulary qua bảng `QuestionVocabularies`), Vocabulary, Flashcard, ExamAttempt (+AttemptAnswer, RetryAnswer), PracticeAnswer.
- `Features/Exams`: ExamsController, AttemptsController (làm đề → nộp → `mistakes` sửa câu sai). Đáp án khi sửa câu sai xáo theo seed cố định.
- `Features/Practice`: ôn câu sai theo lịch sử. `WeaknessTracker` (thuần, có test) gom sự kiện từ AttemptAnswer (chỉ lượt đã nộp), câu bỏ trống (tính sai tại `CompletedAt`), RetryAnswer, PracticeAnswer.
- `Features/Flashcards`: `GET api/flashcards/review` (hàng ôn: thẻ chưa ôn trước, rồi thẻ ôn lâu nhất), `POST {id}/forgot` (chưa nhớ), `DELETE {id}` (đã nhớ); stats theo `tzOffsetMinutes`.
- `Features/Vocabularies`: CRUD + tìm kiếm. `Vocabulary.SearchText` = romaji + Hán Việt + nghĩa + origin đã bỏ dấu, tự cập nhật trong `AppDbContext.SaveChanges*`.
- `Features/Admin`: import/export đề JSON; `ContentSyncService` + `POST api/admin/content/sync` đồng bộ `content/` → DB (chạy cả lúc khởi động trong `DbSeeder`). Đề trùng mã thì bỏ qua; từ vựng upsert, chỉ tạo thẻ cho từ mới; file lỗi chỉ báo lỗi, không chặn.
- `Features/Vocabularies/VocabularyUpserter`: upsert từ vựng theo (Term, Reading), trường null giữ giá trị cũ (dùng chung cho nhập đề và nhập từ).
- `Features/Sentences`: trò ghép câu. `SentenceSet` (mã, loại, độ khó) → `Sentence` (+`SentenceResult` mỗi lần ghép xong), đồng bộ từ `content/sentences/` qua `SentenceImportService` (bộ upsert theo `Code`, câu theo `Text` = prefix + chunks + suffix; xoá câu/bộ không còn trong file chỉ khi mọi file hợp lệ). `Alternatives` lưu jsonb. API: `GET api/sentence-sets?level`, `GET api/sentence-sets/{id}`, `POST api/sentences/{id}/results`, `DELETE api/sentence-sets/{id}` (xoá cả file nguồn trong `content/sentences/` để đồng bộ không tạo lại).
- `Features/Grammar`: `GET api/grammar` đọc mọi file `content/grammar/Nx.json` (`GrammarService`, kiểm tra mã, ví dụ phải có `__…__`); file lỗi → 500 kèm danh sách lỗi.
- `Features/NewWords`: `WordNote` (từ ghi trong lúc làm đề — giao diện đã bỏ, chỉ còn API) và `POST api/vocabularies/import` (`VocabularyImportService`, dùng chung với đồng bộ).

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
- `src/components/`: `ui.tsx` (Button, `Pressable` (vùng bấm vẫn copy được chữ), Card có `tone`, Badge…), `QuestionView` (phím 1–4), `VocabularyPanel` (nút "+ Ghi nhớ"), `VocabularyImportCard` (thêm từ bằng JSON, cuối trang Flashcard), `RichText` (`__x__` → gạch chân), `Layout`.
- `src/pages/`: Home, ExamList, ExamDetail, Attempt, Result, Mistakes, Practice, Sentences (danh sách bộ), SentenceSet (tổng quan + chơi một bộ), Grammar, FlashcardReview, FlashcardList, Admin.
- `lib/useStored.ts`: state nhớ trong localStorage (tab cấp độ ở Ghép câu, Ngữ pháp); `lib/format.ts` `foldText` để tìm không dấu ở frontend.
- `lib/sentenceGame.ts`: logic thuần của trò ghép câu (xáo ô, kiểm tra ô tiếp theo theo mọi thứ tự hợp lệ, gợi ý).
- Thiết kế: nền giấy `#faf8f4`, mực `#1c1a17`, màu nhấn đỏ son `shu` (`#c2410c`); font Be Vietnam Pro + Noto Sans JP. Text tiếng Nhật đặt `lang="ja"`.
- Khi thêm DTO/trường mới ở backend, nhớ cập nhật `types.ts`, `AttemptMappings.ToVocabularyDto`, `FlashcardDto.Projection`, export trong `ExamImportService`.

## Ý tưởng còn để ngỏ
- Thêm đề mẫu N5/N4 (người dùng sẽ bổ sung sau).
- Phần nghe (聴解).
