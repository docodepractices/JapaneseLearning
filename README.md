# Japanese Learning – Luyện thi JLPT & Flashcard

- **backend/** – ASP.NET Core 10 Web API + EF Core + PostgreSQL
- **frontend/** – React 19 + TypeScript + Vite + Tailwind CSS 4 + React Router + TanStack Query

## Chạy backend

```bash
docker compose up -d                       # Postgres ở cổng 5433
cd backend
dotnet tool restore                        # cài dotnet-ef
dotnet run --project src/JapaneseLearning.Api --launch-profile http
```

Ở môi trường Development, app tự chạy migration và đồng bộ đề + từ vựng trong thư mục [`content/`](content/README.md).

- Thử API: http://localhost:5074/scalar
- File request mẫu: `src/JapaneseLearning.Api/JapaneseLearning.Api.http`
- Test: `dotnet test`

Tạo migration mới: `dotnet ef migrations add <Ten> -p src/JapaneseLearning.Api -o Data/Migrations`

## API chính

| Chức năng | Endpoint |
|---|---|
| Danh sách / chi tiết đề | `GET /api/exams?level=N5`, `GET /api/exams/{id}` |
| Bắt đầu làm đề | `POST /api/exams/{id}/attempts` |
| Trả lời 1 câu → đáp án đúng + giải thích + từ vựng | `POST /api/attempts/{id}/answers` |
| Xem lại / tiếp tục lượt làm | `GET /api/attempts/{id}` |
| Nộp bài → điểm theo từng phần | `POST /api/attempts/{id}/complete` |
| Thêm / gỡ từ khỏi flashcard | `POST /api/flashcards`, `DELETE /api/flashcards/by-vocabulary/{vocabId}` |
| Thẻ cần ôn hôm nay | `GET /api/flashcards/due` |
| Ôn thẻ (SM-2) | `POST /api/flashcards/{id}/review` `{ "rating": "Again\|Hard\|Good\|Easy" }` |
| Thống kê | `GET /api/flashcards/stats?tzOffsetMinutes=420` |
| Từ điển | `GET/POST/PUT/DELETE /api/vocabularies` |
| Ôn câu sai theo lịch sử | `GET /api/practice/summary`, `GET /api/practice/questions?level=&section=&limit=`, `POST /api/practice/answers` |
| Từ mới ghi khi làm đề | `GET/POST /api/word-notes`, `DELETE /api/word-notes/{id}` |
| Nhập hàng loạt từ vựng → flashcard | `POST /api/vocabularies/import` `{ "items": [ { "noteId", "term", "reading", "meaning", … } ] }` |
| Nhập / xuất đề (JSON) | `POST /api/admin/exams/import`, `GET /api/admin/exams/{id}/export` |

Định dạng JSON của đề và từ vựng: xem [`content/README.md`](content/README.md). Đồng bộ thủ công: `POST /api/admin/content/sync`.
Trong nội dung câu hỏi, phần gạch chân viết trong `__hai dấu gạch dưới__`.
Với từ ngoại lai katakana, điền `"origin": "coffee"` (mặc định hiểu là tiếng Anh; ngôn ngữ khác thì ghi rõ, vd `"Arbeit (tiếng Đức)"`).

## Chạy frontend

```bash
cd frontend
npm install
npm run dev        # http://localhost:5173, /api được proxy sang backend :5074
```

## Luồng học

1. **Luyện đề** – chọn đáp án → hiện ngay đúng/sai, giải thích, giải thích từng đáp án và các từ vựng liên quan (bấm "+ Ghi nhớ" để lưu flashcard). Phím 1–4 chọn đáp án, Enter sang câu tiếp.
2. **Nộp bài** → điểm theo từng phần thi.
3. **Sửa câu sai** (bắt buộc) – làm lại các câu sai/bỏ trống; chọn sai thì câu quay lại cuối hàng đợi với thứ tự đáp án mới, tới khi tất cả đều đúng. API: `GET /api/attempts/{id}/mistakes`, `POST /api/attempts/{id}/mistakes/answers`.
4. **Flashcard** – ôn theo SM-2 (Space lật thẻ, 1–4 đánh giá). Tìm kiếm hỗ trợ tiếng Việt không dấu. Mặt sau: từ có Kanji hiện cách đọc kana, romaji, Hán Việt, nghĩa; từ chỉ có kana hiện nghĩa (kèm từ gốc với từ ngoại lai katakana).
5. **Ôn câu sai** (đã ẩn khỏi giao diện, vẫn mở được ở /practice) – gom các câu từng sai qua mọi lượt làm, câu sai nhiều nhất ra trước; câu rời danh sách khi trả lời đúng 2 lần liên tiếp (sai lại thì quay về).
6. **Từ mới** – khi làm đề, bôi đen chữ hoặc gõ vào ô "Từ mới" dưới câu hỏi. Sau đó copy danh sách (trang /words hoặc trang kết quả) gửi cho Claude; Claude soạn nghĩa, Hán Việt, ví dụ và nhập qua API, từ vào thẳng flashcard.
