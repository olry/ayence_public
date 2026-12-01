using Ayence.Learning.Scheduling;

namespace Ayence.Tests;

public sealed class FsrsTests
{
    private static readonly DateTimeOffset T0 = new(2026, 9, 5, 12, 0, 0, TimeSpan.Zero);
    private readonly Fsrs _fsrs = new();

    [Fact]
    public void First_review_produces_valid_state_and_at_least_one_day()
    {
        var first = _fsrs.Review(null, Grade.Good, T0);
        Assert.True(first.State.Stability > 0);
        Assert.InRange(first.State.Difficulty, 1, 10);
        Assert.True(first.IntervalDays >= 1);
        Assert.Equal(1, first.State.Reps);
    }

    [Fact]
    public void Intervals_order_again_good_easy()
    {
        var again = _fsrs.Review(null, Grade.Again, T0).IntervalDays;
        var good = _fsrs.Review(null, Grade.Good, T0).IntervalDays;
        var easy = _fsrs.Review(null, Grade.Easy, T0).IntervalDays;
        Assert.True(again <= good && good <= easy, $"{again} <= {good} <= {easy}");
    }

    [Fact]
    public void Again_yields_higher_difficulty_than_easy() =>
        Assert.True(_fsrs.Review(null, Grade.Again, T0).State.Difficulty > _fsrs.Review(null, Grade.Easy, T0).State.Difficulty);

    [Fact]
    public void Intervals_grow_with_repeated_success_and_respect_the_maximum()
    {
        CardState? card = null;
        var intervals = new List<int>();
        for (var i = 0; i < 6; i++)
        {
            var outcome = _fsrs.Review(card, Grade.Good, T0.AddDays(i * 40));
            card = outcome.State;
            intervals.Add(outcome.IntervalDays);
        }
        for (var i = 1; i < intervals.Count; i++) Assert.True(intervals[i] >= intervals[i - 1], string.Join(" → ", intervals));
        Assert.True(intervals[^1] <= 365);
    }

    [Fact]
    public void A_lapse_collapses_the_interval_and_counts()
    {
        CardState? card = null;
        for (var i = 0; i < 6; i++) card = _fsrs.Review(card, Grade.Good, T0.AddDays(i * 40)).State;
        var mature = _fsrs.Interval(card!.Stability);
        var lapsed = _fsrs.Review(card, Grade.Again, T0.AddDays(300));
        Assert.True(lapsed.IntervalDays < mature, $"{mature} → {lapsed.IntervalDays}");
        Assert.Equal(1, lapsed.State.Lapses);
        Assert.Equal(card.Reps + 1, lapsed.State.Reps);
    }

    [Fact]
    public void Retrievability_is_one_at_zero_elapsed_and_decays()
    {
        Assert.Equal(1.0, Fsrs.Retrievability(0, 10), 9);
        var near = Fsrs.Retrievability(5, 10);
        var far = Fsrs.Retrievability(200, 10);
        Assert.True(near > far && far > 0 && near < 1);
    }

    [Fact]
    public void Difficulty_and_stability_stay_clamped_under_repeated_lapses()
    {
        CardState? card = null;
        for (var i = 0; i < 40; i++) card = _fsrs.Review(card, Grade.Again, T0.AddDays(i)).State;
        Assert.InRange(card!.Difficulty, 1, 10);
        Assert.True(card.Stability >= 0.01);
    }

    [Fact]
    public void Preview_returns_one_interval_per_grade()
    {
        var preview = _fsrs.Preview(null, T0);
        Assert.Equal(4, preview.Count);
        Assert.True(preview[Grade.Again] <= preview[Grade.Easy]);
    }

    [Fact]
    public void Interleave_never_puts_two_items_from_the_same_topic_back_to_back()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid(); var c = Guid.NewGuid();
        var items = Enumerable.Range(0, 5).Select(_ => a).Concat(Enumerable.Range(0, 5).Select(_ => b)).Concat(Enumerable.Range(0, 5).Select(_ => c)).ToList();
        var mixed = Queue.Interleave(items, x => x);
        Assert.Equal(15, mixed.Count);
        for (var i = 1; i < mixed.Count; i++) Assert.NotEqual(mixed[i - 1], mixed[i]);
    }

    [Fact]
    public void Interleave_keeps_every_item_when_lopsided()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid();
        var items = Enumerable.Range(0, 10).Select(_ => a).Append(b).ToList();
        Assert.Equal(11, Queue.Interleave(items, x => x).Count);
    }

    [Fact]
    public void Mastery_is_zero_unseen_and_bounded()
    {
        Assert.Equal(0, Queue.Mastery([null, null], T0));
        var seen = _fsrs.Review(null, Grade.Good, T0).State;
        var m = Queue.Mastery([seen, null], T0);
        Assert.True(m > 0 && m <= 1);
    }

    [Fact]
    public void Streak_counts_consecutive_days_and_survives_a_day_not_yet_studied()
    {
        var today = new DateOnly(2026, 9, 5);
        Assert.Equal(0, Queue.Streak([], today));
        Assert.Equal(3, Queue.Streak([today, today.AddDays(-1), today.AddDays(-2)], today));
        Assert.Equal(2, Queue.Streak([today.AddDays(-1), today.AddDays(-2)], today));
        Assert.Equal(0, Queue.Streak([today.AddDays(-2)], today));
    }
}
