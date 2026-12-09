using HanLo.Core.Entities;

namespace HanLo.Core.Learning;

public enum Rating { Again = 1, Hard = 2, Good = 3, Easy = 4 }

/// <summary>
/// Lịch ôn ngắt quãng kiểu SM-2 rút gọn, giữ đúng công thức của bản React (store.js) để hành vi không đổi:
/// Quên → 1 phút, giảm ease 0.2; Khó → 6 phút (thẻ mới) hoặc ivl × 1.2; Nhớ → 1 ngày rồi ivl × ease; Dễ → 4 ngày rồi ivl × ease × 1.3.
/// </summary>
public static class Srs
{
    public const double MinEase = 1.3;

    public static void Apply(ReviewCard c, Rating r, DateTime now)
    {
        var isNew = c.Reps == 0 || c.Interval < 1;
        switch (r)
        {
            case Rating.Again:
                c.Interval = 0;
                c.Due = now.AddMinutes(1);
                c.Ease = Math.Max(MinEase, c.Ease - 0.2);
                c.Lapses++;
                c.Reps = 0;
                return;
            case Rating.Hard:
                c.Ease = Math.Max(MinEase, c.Ease - 0.15);
                if (isNew) { c.Interval = 0; c.Due = now.AddMinutes(6); }
                else { c.Interval = Math.Max(1, c.Interval * 1.2); c.Due = now.AddDays(c.Interval); }
                c.Reps++;
                return;
            case Rating.Good:
                c.Interval = isNew ? 1 : c.Interval * c.Ease;
                break;
            case Rating.Easy:
                c.Interval = c.Reps == 0 ? 4 : Math.Max(c.Interval, 1) * c.Ease * 1.3;
                c.Ease += 0.15;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(r));
        }
        // Làm tròn như Math.round của JS (0.5 lên), không dùng banker rounding mặc định của .NET
        c.Interval = Math.Round(c.Interval, 1, MidpointRounding.AwayFromZero);
        c.Due = now.AddDays(c.Interval);
        c.Reps++;
    }

    /// <summary>Xem trước khoảng chờ của từng mức chấm (hiện dưới nút).</summary>
    public static TimeSpan Preview(ReviewCard c, Rating r, DateTime now)
    {
        var copy = new ReviewCard { Due = c.Due, Interval = c.Interval, Ease = c.Ease, Reps = c.Reps, Lapses = c.Lapses };
        Apply(copy, r, now);
        return copy.Due - now;
    }
}
