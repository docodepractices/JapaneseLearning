using JapaneseLearning.Api.Features.Practice;

namespace JapaneseLearning.Tests;

public class WeaknessTrackerTests
{
    private static readonly DateTime T0 = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static AnswerEvent E(int q, bool ok, int minute) => new(q, ok, T0.AddMinutes(minute));

    [Fact]
    public void NeverWrong_IsNotTracked()
    {
        Assert.Empty(WeaknessTracker.Compute([E(1, true, 0), E(1, true, 5)]));
    }

    [Fact]
    public void StreakCountsOnlyAfterLastWrong_EvenIfEventsUnordered()
    {
        var w = Assert.Single(WeaknessTracker.Compute([E(1, true, 30), E(1, false, 10), E(1, true, 0), E(1, true, 20)]));
        Assert.Equal(1, w.WrongCount);
        Assert.Equal(2, w.CorrectStreak);
        Assert.True(w.Mastered);
    }

    [Fact]
    public void WrongAgain_ResetsStreak()
    {
        var w = Assert.Single(WeaknessTracker.Compute([E(1, false, 0), E(1, true, 1), E(1, true, 2), E(1, false, 3)]));
        Assert.Equal(2, w.WrongCount);
        Assert.Equal(0, w.CorrectStreak);
        Assert.False(w.Mastered);
    }

    [Fact]
    public void Pending_OrdersByWrongCountThenRecency_AndSkipsMastered()
    {
        var all = WeaknessTracker.Compute([
            E(1, false, 0),                                  // 1 lần sai, cũ
            E(2, false, 0), E(2, false, 1),                  // 2 lần sai
            E(3, false, 5),                                  // 1 lần sai, mới hơn
            E(4, false, 0), E(4, true, 1), E(4, true, 2),    // đã thuộc
        ]);
        Assert.Equal([2, 3, 1], WeaknessTracker.Pending(all).Select(w => w.QuestionId));
    }
}
