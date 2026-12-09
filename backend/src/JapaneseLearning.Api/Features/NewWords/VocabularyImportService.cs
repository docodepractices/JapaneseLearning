using JapaneseLearning.Api.Data;
using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Vocabularies;
using Microsoft.EntityFrameworkCore;

namespace JapaneseLearning.Api.Features.NewWords;

public class VocabularyImportService(AppDbContext db, VocabularyUpserter upserter, TimeProvider clock)
{
    /// <summary>
    /// Nhập hàng loạt từ vựng (upsert theo Term + Reading).
    /// <list type="bullet">
    /// <item>Gọi từ API (<paramref name="fromContentSync"/> = false): thêm mọi từ vào flashcard (nếu chưa có) và đánh dấu
    /// các ghi chú từ mới khớp (theo NoteId, hoặc chữ trùng Term/Reading) là đã xử lý.</item>
    /// <item>Đồng bộ từ thư mục content (true): chỉ tạo flashcard cho từ <b>mới tạo</b> trong DB — để khôi phục sau khi
    /// xoá DB mà không thêm lại thẻ người dùng đã chủ động gỡ; không đụng tới ghi chú.</item>
    /// </list>
    /// </summary>
    public async Task<VocabularyImportResult> ImportAsync(VocabularyImportRequest req, bool fromContentSync, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var (map, created, updated) = await upserter.UpsertAsync(req.Items, now, ct);
        var newlyCreated = map.Values.Where(v => db.Entry(v).State == EntityState.Added).ToHashSet();
        await db.SaveChangesAsync(ct);

        var pending = fromContentSync ? [] : await db.WordNotes.Where(n => n.ProcessedAt == null).ToListAsync(ct);
        var vocabIds = map.Values.Select(v => v.Id).ToList();
        var cards = await db.Flashcards.Where(c => vocabIds.Contains(c.VocabularyId))
            .ToDictionaryAsync(c => c.VocabularyId, ct);

        var results = new List<VocabularyImportItemResult>();
        int cardsAdded = 0, notesResolved = 0;
        foreach (var item in req.Items.DistinctBy(VocabularyUpserter.Key))
        {
            var vocab = map[VocabularyUpserter.Key(item)];
            var notes = pending.Where(n => n.ProcessedAt == null &&
                (item.NoteId is { } nid ? n.Id == nid : n.Text == vocab.Term || n.Text == vocab.Reading)).ToList();
            foreach (var note in notes)
            {
                note.ProcessedAt = now;
                note.VocabularyId = vocab.Id;
            }
            notesResolved += notes.Count;

            var wantCard = req.AddToFlashcards && (!fromContentSync || newlyCreated.Contains(vocab));
            if (wantCard && !cards.ContainsKey(vocab.Id))
            {
                var card = new Flashcard
                {
                    VocabularyId = vocab.Id,
                    SourceQuestionId = notes.Select(n => n.QuestionId).FirstOrDefault(q => q != null),
                    DueAt = now,
                    CreatedAt = now,
                };
                db.Flashcards.Add(card);
                cards[vocab.Id] = card;
                cardsAdded++;
            }
            results.Add(new VocabularyImportItemResult(vocab.Term, vocab.Reading, vocab.Id, null, notes.Select(n => n.Id).ToList()));
        }
        await db.SaveChangesAsync(ct);

        return new VocabularyImportResult(created, updated, cardsAdded, notesResolved,
            results.Select(r => r with { FlashcardId = cards.TryGetValue(r.VocabularyId, out var c) ? c.Id : null }).ToList());
    }
}
