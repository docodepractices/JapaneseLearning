using JapaneseLearning.Api.Domain;
using JapaneseLearning.Api.Features.Flashcards;

namespace JapaneseLearning.Tests;

public class Sm2SchedulerTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly SrsState NewCard = new(0, Srs.DefaultEaseFactor, 0, 0);

    [Theory]
    [InlineData(ReviewRating.Hard, 1)]
    [InlineData(ReviewRating.Good, 1)]
    [InlineData(ReviewRating.Easy, 4)]
    public void New_card_first_review_intervals(ReviewRating rating, int expectedDays)
    {
        var r = Sm2Scheduler.Review(NewCard, rating, Now);

        Assert.Equal(1, r.State.Repetitions);
        Assert.Equal(expectedDays, r.State.IntervalDays);
        Assert.Equal(Now.AddDays(expectedDays), r.DueAt);
    }

    [Fact]
    public void Good_repeatedly_follows_sm2_progression()
    {
        var s = NewCard;
        var intervals = new List<int>();
        for (var i = 0; i < 4; i++)
        {
            s = Sm2Scheduler.Review(s, ReviewRating.Good, Now).State;
            intervals.Add(s.IntervalDays);
        }

        // 1 → 6 → 6*2.5=15 → 15*2.5=37.5≈38 (EF không đổi với Good)
        Assert.Equal([1, 6, 15, 38], intervals);
        Assert.Equal(2.5, s.EaseFactor);
    }

    [Fact]
    public void Again_resets_card_and_relearns_soon()
    {
        var learned = new SrsState(5, 2.5, 40, 0);

        var r = Sm2Scheduler.Review(learned, ReviewRating.Again, Now);

        Assert.Equal(0, r.State.Repetitions);
        Assert.Equal(0, r.State.IntervalDays);
        Assert.Equal(1, r.State.Lapses);
        Assert.Equal(2.3, r.State.EaseFactor, 3);
        Assert.Equal(Now + Sm2Scheduler.RelearnDelay, r.DueAt);
    }

    [Fact]
    public void Hard_lowers_ease_and_grows_interval_slowly()
    {
        var s = new SrsState(3, 2.5, 10, 0);

        var r = Sm2Scheduler.Review(s, ReviewRating.Hard, Now);

        Assert.Equal(2.36, r.State.EaseFactor, 3);
        Assert.Equal(12, r.State.IntervalDays);
    }

    [Fact]
    public void Easy_grows_faster_than_good()
    {
        var s = new SrsState(3, 2.5, 10, 0);

        var good = Sm2Scheduler.Review(s, ReviewRating.Good, Now).State.IntervalDays;
        var easy = Sm2Scheduler.Review(s, ReviewRating.Easy, Now).State.IntervalDays;

        Assert.True(easy > good, $"easy={easy}, good={good}");
    }

    [Fact]
    public void Ease_factor_never_drops_below_minimum()
    {
        var s = new SrsState(0, Srs.MinEaseFactor, 0, 0);

        for (var i = 0; i < 5; i++)
            s = Sm2Scheduler.Review(s, ReviewRating.Again, Now).State;
        s = Sm2Scheduler.Review(s, ReviewRating.Hard, Now).State;

        Assert.Equal(Srs.MinEaseFactor, s.EaseFactor);
    }
}
