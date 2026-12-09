namespace JapaneseLearning.Api.Features.Practice;

public record AnswerEvent(int QuestionId, bool IsCorrect, DateTime At);

/// <param name="WrongCount">Tổng số lần sai (kể cả bỏ trống khi nộp bài).</param>
/// <param name="CorrectStreak">Số lần đúng liên tiếp tính từ lần sai gần nhất.</param>
public record QuestionWeakness(int QuestionId, int WrongCount, int CorrectStreak, DateTime LastWrongAt)
{
    public bool Mastered => CorrectStreak >= WeaknessTracker.MasteryStreak;
}

/// <summary>
/// Tính mức "yếu" của từng câu từ toàn bộ lịch sử trả lời (làm đề, sửa câu sai, ôn tập).
/// Câu từng sai sẽ nằm trong danh sách ôn cho tới khi trả lời đúng <see cref="MasteryStreak"/> lần liên tiếp;
/// sai lại thì quay về danh sách.
/// </summary>
public static class WeaknessTracker
{
    public const int MasteryStreak = 2;

    /// <summary>Chỉ trả về các câu đã từng sai ít nhất một lần.</summary>
    public static List<QuestionWeakness> Compute(IEnumerable<AnswerEvent> events)
    {
        var result = new List<QuestionWeakness>();
        foreach (var group in events.GroupBy(e => e.QuestionId))
        {
            int wrong = 0, streak = 0;
            DateTime lastWrong = default;
            foreach (var e in group.OrderBy(e => e.At))
            {
                if (e.IsCorrect) streak++;
                else
                {
                    wrong++;
                    streak = 0;
                    lastWrong = e.At;
                }
            }
            if (wrong > 0) result.Add(new QuestionWeakness(group.Key, wrong, streak, lastWrong));
        }
        return result;
    }

    /// <summary>Thứ tự ôn: sai nhiều trước, cùng số lần sai thì câu mới sai gần đây trước.</summary>
    public static IEnumerable<QuestionWeakness> Pending(IEnumerable<QuestionWeakness> items) =>
        items.Where(w => !w.Mastered)
            .OrderByDescending(w => w.WrongCount)
            .ThenBy(w => w.CorrectStreak)
            .ThenByDescending(w => w.LastWrongAt);
}
