# Nội dung học (đề thi + từ vựng)

Thư mục này là **nơi lưu gốc** của toàn bộ đề và từ vựng. Database được dựng lại từ đây:
backend tự đồng bộ khi khởi động (môi trường Development), hoặc gọi `POST /api/admin/content/sync`
(nút "Đồng bộ thư mục content" ở trang Quản lý đề). Xoá database cũng không mất đề và từ.

```
content/
├── exams/
│   ├── N5/ N4/ N3/ N2/ N1/
│   │   └── N2-0001-tong-hop.json     ← tên file bắt đầu bằng mã đề
├── vocabularies/
│   └── 2026-12-09-n2-0001.json        ← mỗi lần thêm từ là một file
├── sentences/
│   └── N5/ N4/ N3/ N2/ N1/
│       └── N3-G01-hang-ngay.json      ← mỗi file một bộ câu ghép
└── grammar/
    └── N3.json                        ← mẫu ngữ pháp của một cấp (tab Ngữ pháp)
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

## Bộ câu ghép — `sentences/Nx/Nx-Knn-ten-ngan.json`
Dùng cho tab **Ghép câu**. Mỗi file là **một bộ**, chơi trọn bộ để không lặp lại câu đã làm.
Mã bộ `Nx-Knn`: cấp độ + chữ cái loại + số thứ tự 2 chữ số trong cùng cấp và loại (vd `N3-G01`, `N3-J02`).
Tên file bắt đầu bằng mã, thư mục = `level`.

| `kind` | Chữ | Người học thấy | Bắt buộc |
|---|---|---|---|
| `Conversation` (giao tiếp) | G | câu của người kia (`context`) + nghĩa câu đáp | `context` |
| `Jlpt` (文の文法2 ★) | J | `prefix` ＿ ＿ ★ ＿ `suffix`, nghĩa bị ẩn | đúng 4 `chunks`, `star` 0–3, `prefix`/`suffix`; **không** `distractors`/`alternatives` |
| `Pattern` (mẫu câu) | M | nghĩa tiếng Việt, ghép cả câu | — |

`difficulty` (`Easy` | `Medium` | `Hard`) do người soạn đánh giá cho cả bộ, **không chỉ theo độ dài**:
- ngữ pháp: mẫu cơ bản của cấp đó → mẫu hay ra đề, nhiều mẫu lồng nhau, mệnh đề bổ nghĩa danh từ;
- văn phong (bộ giao tiếp): thân mật → lịch sự → kính ngữ;
- độ dài và mức dễ đặt nhầm chỗ của các ô. Dạng JLPT ★ là phần khó nhất của đề thi nên tối thiểu `Medium`.

```json
{
  "code": "N3-J01",
  "level": "N3",
  "kind": "Jlpt",
  "difficulty": "Medium",
  "title": "Sắp xếp câu ★ – bộ 1",
  "description": "…",
  "items": [
    {
      "meaning": "Trong lúc đang gọi điện thì tàu đã đến mất.",
      "prefix": "電話を",
      "chunks": ["している", "うちに", "電車が", "来て"],
      "suffix": "しまった。",
      "star": 1,
      "reading": "でんわを している うちに でんしゃが きて しまった。",
      "grammar": "〜ているうちに",
      "note": "giải thích tiếng Việt"
    },
    {
      "context": "A：週末、何してたの？",
      "contextMeaning": "Cuối tuần cậu làm gì thế?",
      "meaning": "Mình ở nhà xem phim suốt.",
      "chunks": ["ずっと", "家で", "映画を", "見てた。"],
      "alternatives": [["家で", "ずっと", "映画を", "見てた。"]],
      "distractors": ["見ました。"]
    }
  ]
}
```
(ví dụ thứ hai là một câu của bộ `Conversation`, ghép chung chỉ để minh hoạ các trường)
- `chunks`: các ô theo thứ tự đúng (2–14 ô); dấu câu dính vào ô trước. Câu đầy đủ = `prefix` + các ô + `suffix`, là khoá duy nhất.
- `alternatives`: thứ tự khác **cũng đúng**, mỗi cái là hoán vị của `chunks`. Thiếu thì người học bấm thứ tự đúng vẫn bị báo sai.
- `distractors`: ô nhiễu (sai ngữ pháp, sai văn phong, sai nghĩa), không trùng ô đúng.
- Khi đồng bộ: upsert bộ theo mã, câu theo nội dung; chuyển câu sang bộ khác vẫn giữ lịch sử. Câu/bộ không còn trong file nào bị xoá (kèm kết quả chơi). Sửa chữ trong câu = câu mới.
- Xoá bộ bằng nút thùng rác trong tab Ghép câu sẽ **xoá luôn file** của bộ (khôi phục bằng `git checkout -- <file>`).
- Bộ có `-pv-` trong tên file (ôn phỏng vấn, chứa thông tin cá nhân) bị `.gitignore` bỏ qua: chỉ lưu ở máy, không lên git, xoá rồi thì không khôi phục bằng git được.

## Ngữ pháp — `grammar/Nx.json`
Tab **Ngữ pháp** đọc thẳng các file này (không qua DB, sửa file là thấy ngay sau khi tải lại trang). Mỗi cấp một file.

```json
{
  "level": "N3",
  "title": "Ngữ pháp N3",
  "description": "…",
  "items": [
    {
      "id": "N3-01",
      "pattern": "〜うちに",
      "meaning": "nhân lúc còn…; trong lúc đang…",
      "form": "Vる・Vている・Vない／Aい／Naな／Nの ＋ うちに",
      "group": "Thời gian",
      "usages": [
        { "meaning": "Nhân lúc trạng thái chưa đổi thì làm",
          "examples": [{ "ja": "日本に__いるうちに__、富士山に登りたい。", "vi": "Nhân lúc còn ở Nhật, tôi muốn leo núi Phú Sĩ." }] }
      ],
      "note": "Lưu ý ngắn; nhắc mã mẫu khác (N3-58) sẽ thành link."
    }
  ]
}
```
- `id` = cấp độ + số thứ tự (theo sách nguồn), duy nhất; đề và bộ ghép câu tham chiếu mẫu bằng mã này.
- Viết **ngắn gọn**: mỗi cách dùng 1–2 ví dụ ngắn (tối đa 4), phần ngữ pháp trong ví dụ bắt buộc gạch chân `__…__`.
- `usages[].meaning` bỏ trống nếu mẫu chỉ có một nghĩa; `usages[].form` dùng khi mỗi cách dùng nối khác nhau (vd kính ngữ).
- `group`: nhóm để lọc (Thời gian, Căn cứ & nguyên nhân, Điều kiện & giả định…), dùng lại tên nhóm đã có.

`cd backend && dotnet test` kiểm tra định dạng mọi file trong thư mục này.
