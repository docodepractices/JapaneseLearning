using JapaneseLearning.Api.Domain;

namespace JapaneseLearning.Api.Features.Flashcards;

public readonly record struct SrsState(int Repetitions, double EaseFactor, int IntervalDays, int Lapses);

public readonly record struct SrsResult(SrsState State, DateTime DueAt);

/// <summary>
/// Thuật toán SM-2 (SuperMemo 2) rút gọn với 4 mức đánh giá như Anki:
/// <list type="bullet">
/// <item>Again: quên → học lại, xuất hiện lại sau 10 phút, giảm độ dễ.</item>
/// <item>Hard (q=3) / Good (q=4) / Easy (q=5): tăng khoảng cách ôn theo hệ số dễ (EF).</item>
/// </list>
/// </summary>
public static class Sm2Scheduler
{
    public static readonly TimeSpan RelearnDelay = TimeSpan.FromMinutes(10);

    public static SrsResult Review(SrsState s, ReviewRating rating, DateTime nowUtc)
    {
        if (rating == ReviewRating.Again)
        {
            var failed = s with
            {
                Repetitions = 0,
                IntervalDays = 0,
                Lapses = s.Lapses + 1,
                EaseFactor = Math.Max(Srs.MinEaseFactor, s.EaseFactor - 0.2),
            };
            return new SrsResult(failed, nowUtc + RelearnDelay);
        }

        var q = rating switch { ReviewRating.Hard => 3, ReviewRating.Good => 4, _ => 5 };
        var ef = s.EaseFactor + (0.1 - (5 - q) * (0.08 + (5 - q) * 0.02));
        ef = Math.Round(Math.Max(Srs.MinEaseFactor, ef), 2);

        var interval = s.Repetitions switch
        {
            0 => rating switch { ReviewRating.Easy => 4, _ => 1 },
            1 => rating switch { ReviewRating.Hard => 3, ReviewRating.Easy => 8, _ => 6 },
            _ => rating switch
            {
                ReviewRating.Hard => Math.Max(s.IntervalDays + 1, (int)Math.Round(s.IntervalDays * 1.2)),
                ReviewRating.Easy => (int)Math.Round(s.IntervalDays * ef * 1.3),
                _ => (int)Math.Round(s.IntervalDays * ef),
            },
        };

        var next = s with { Repetitions = s.Repetitions + 1, EaseFactor = ef, IntervalDays = interval };
        return new SrsResult(next, nowUtc.AddDays(interval));
    }

    public static SrsState StateOf(Flashcard c) => new(c.Repetitions, c.EaseFactor, c.IntervalDays, c.Lapses);

    public static void Apply(Flashcard c, SrsResult r, DateTime nowUtc)
    {
        c.Repetitions = r.State.Repetitions;
        c.EaseFactor = r.State.EaseFactor;
        c.IntervalDays = r.State.IntervalDays;
        c.Lapses = r.State.Lapses;
        c.DueAt = r.DueAt;
        c.LastReviewedAt = nowUtc;
    }
}
