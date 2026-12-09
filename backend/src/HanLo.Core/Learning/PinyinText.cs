using System.Globalization;
using System.Text;

namespace HanLo.Core.Learning;

public static class PinyinText
{
    /// <summary>"Nǐ hǎo" → "nihao", "lǜ" → "lv": bỏ dấu thanh, ü → v, bỏ khoảng trắng / dấu câu.</summary>
    public static string Plain(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s.ToLowerInvariant().Replace('ü', 'v').Replace("ǖ", "v").Replace("ǘ", "v").Replace("ǚ", "v").Replace("ǜ", "v")
                     .Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            if (ch is >= 'a' and <= 'z') sb.Append(ch);
        }
        return sb.ToString();
    }

    /// <summary>Có chữ Hán không (để biết người dùng đang tra bằng chữ Hán hay pinyin / tiếng Việt).</summary>
    public static bool HasHanzi(string s) => s.Any(c => c >= 0x3400 && c <= 0x9FFF);
}
