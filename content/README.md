# Nội dung học (đề thi + từ vựng)

Thư mục này là **nơi lưu gốc** của toàn bộ đề và từ vựng. Database được dựng lại từ đây:
backend tự đồng bộ khi khởi động (môi trường Development), hoặc gọi `POST /api/admin/content/sync`
(nút "Đồng bộ thư mục content" ở trang Quản lý đề). Xoá database cũng không mất đề và từ.

```
content/
├── exams/
│   ├── N5/ N4/ N3/ N2/ N1/
│   │   └── N2-0001-tong-hop.json     ← tên file bắt đầu bằng mã đề
└── vocabularies/
    └── 2026-12-09-n2-0001.json        ← mỗi lần thêm từ là một file
```

## Đề thi — `exams/Nx/Nx-xxxx-ten-ngan.json`
Định dạng giống `POST /api/admin/exams/import`, **bắt buộc có `code`**, trùng với tên file và thư mục cấp độ.

```json
{
  "code": "N2-0002",
  "title": "Ngữ pháp tổng hợp 1",
  "description": "…",
  "level": "N2",
  "durationMinutes": 30,
  "questions": [
    {
      "section": "Grammar",
      "passage": null,
      "content": "câu hỏi, phần gạch chân viết __như thế này__",
      "explanation": "vì sao đáp án đúng (tiếng Việt)",
      "options": [
        { "content": "…", "isCorrect": true },
        { "content": "…", "explanation": "vì sao sai" }
      ]
    }
  ]
}
```
- `section`: `Kanji` | `Vocabulary` | `Grammar` | `Reading`; đoạn văn đọc hiểu đặt trong `passage`.
- Mỗi câu đúng 1 đáp án `isCorrect: true`. Không cần `vocabularies`.
- Mã đề đã có trong DB thì file bị bỏ qua: muốn sửa một đề đã nhập thì xoá đề trong app trước (mất lịch sử làm đề đó), rồi đồng bộ lại.

## Từ vựng — `vocabularies/YYYY-MM-DD-mo-ta.json`
Định dạng giống `POST /api/vocabularies/import`:

```json
{
  "items": [
    { "term": "慎重", "reading": "しんちょう", "romaji": "shinchou", "hanViet": "THẬN TRỌNG",
      "meaning": "thận trọng", "wordType": "Tính từ đuôi な", "level": "N3",
      "example": "…", "exampleReading": "…", "exampleMeaning": "…" },
    { "term": "コーヒー", "reading": "コーヒー", "origin": "coffee", "meaning": "cà phê" }
  ]
}
```
Khi đồng bộ: từ được thêm hoặc cập nhật (khoá theo term + reading). Chỉ từ **mới xuất hiện trong DB** mới được
tạo flashcard, nên thẻ bạn đã chủ động gỡ sẽ không bị thêm lại.

`cd backend && dotnet test` kiểm tra định dạng mọi file trong thư mục này.
