using FluentAssertions;
using HanLo.Api.Services;
using HanLo.Core.Entities;
using HanLo.Core.Learning;

namespace HanLo.Tests;

public class SrsTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static ReviewCard New() => new() { Due = Now, Ease = 2.5 };

    [Fact]
    public void New_card_good_goes_to_one_day()
    {
        var c = New();
        Srs.Apply(c, Rating.Good, Now);
        c.Interval.Should().Be(1);
        c.Due.Should().Be(Now.AddDays(1));
        c.Reps.Should().Be(1);
    }

    [Fact]
    public void Good_after_good_multiplies_by_ease()
    {
        var c = New();
        Srs.Apply(c, Rating.Good, Now);
        Srs.Apply(c, Rating.Good, Now);
        c.Interval.Should().Be(2.5);
        Srs.Apply(c, Rating.Good, Now);
        c.Interval.Should().Be(6.3);  // 2.5 × 2.5 = 6.25 → làm tròn 1 chữ số
    }

    [Fact]
    public void Easy_on_new_card_is_four_days_and_raises_ease()
    {
        var c = New();
        Srs.Apply(c, Rating.Easy, Now);
        c.Interval.Should().Be(4);
        c.Ease.Should().BeApproximately(2.65, 1e-9);
    }

    [Fact]
    public void Again_resets_card_and_counts_lapse()
    {
        var c = New();
        Srs.Apply(c, Rating.Good, Now);
        Srs.Apply(c, Rating.Good, Now);
        Srs.Apply(c, Rating.Again, Now);
        c.Interval.Should().Be(0);
        c.Reps.Should().Be(0);
        c.Lapses.Should().Be(1);
        c.Due.Should().Be(Now.AddMinutes(1));
        c.Ease.Should().BeApproximately(2.3, 1e-9);
    }

    [Fact]
    public void Hard_on_new_card_is_six_minutes()
    {
        var c = New();
        Srs.Apply(c, Rating.Hard, Now);
        c.Due.Should().Be(Now.AddMinutes(6));
    }

    [Fact]
    public void Ease_never_drops_below_minimum()
    {
        var c = New();
        for (var i = 0; i < 20; i++) Srs.Apply(c, Rating.Again, Now);
        c.Ease.Should().Be(Srs.MinEase);
    }

    [Fact]
    public void Preview_does_not_change_the_card()
    {
        var c = New();
        Srs.Preview(c, Rating.Easy, Now).Should().Be(TimeSpan.FromDays(4));
        c.Reps.Should().Be(0);
        c.Due.Should().Be(Now);
    }
}

public class PinyinTextTests
{
    [Theory]
    [InlineData("nǐ hǎo", "nihao")]
    [InlineData("Nǐ Hǎo!", "nihao")]
    [InlineData("lǜ", "lv")]
    [InlineData("nü", "nv")]
    [InlineData("xiè xie", "xiexie")]
    [InlineData("", "")]
    public void Plain_strips_tones_and_spaces(string input, string expected) => PinyinText.Plain(input).Should().Be(expected);

    [Fact]
    public void Detects_hanzi() => (PinyinText.HasHanzi("你好"), PinyinText.HasHanzi("ni hao")).Should().Be((true, false));
}

public class StreakTests
{
    private static readonly DateOnly Today = new(2026, 3, 10);

    [Fact]
    public void Counts_consecutive_days_including_today() =>
        ActivityService.Streak(new HashSet<DateOnly> { Today, Today.AddDays(-1), Today.AddDays(-2), Today.AddDays(-4) }, Today).Should().Be(3);

    [Fact]
    public void Not_studied_today_counts_until_yesterday() =>
        ActivityService.Streak(new HashSet<DateOnly> { Today.AddDays(-1), Today.AddDays(-2) }, Today).Should().Be(2);

    [Fact]
    public void Gap_yesterday_breaks_streak() =>
        ActivityService.Streak(new HashSet<DateOnly> { Today.AddDays(-2) }, Today).Should().Be(0);
}

public class LessonProgressTests
{
    [Fact]
    public void Marking_all_five_parts_completes_lesson()
    {
        var p = new LessonProgress();
        for (var i = 0; i < LessonProgress.PartCount; i++) p.Mark(i);
        p.IsDone.Should().BeTrue();
        p.DoneCount.Should().Be(5);
    }

    [Fact]
    public void Invalid_part_throws() => new LessonProgress().Invoking(p => p.Mark(5)).Should().Throw<ArgumentOutOfRangeException>();
}
