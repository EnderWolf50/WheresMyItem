using System.Globalization;
using System.Linq;

namespace WheresMyItem.Core;

public readonly record struct LevelRange(int Min, int Max)
{
    public bool Contains(int level) => level >= Min && level <= Max;

    public static bool IsOnlyOperator(string text) => ToHalfWidth(text) is "<" or "<=" or "=" or ">=" or ">";

    /// <summary>Reads &lt;60, &lt;=60, =60, &gt;=60 or &gt;60. A bare 60 means up to 60, as in InventorySearchBar.</summary>
    public static LevelRange? Parse(string text)
    {
        var plain = ToHalfWidth(text);
        var number = plain.TrimStart('<', '=', '>');
        if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var level)) return null;

        return plain[..^number.Length] switch
        {
            "" or "<=" => new(int.MinValue, level),
            "<" => new(int.MinValue, level - 1),
            "=" => new(level, level),
            ">=" => new(level, int.MaxValue),
            ">" when level < int.MaxValue => new(level + 1, int.MaxValue),
            _ => null,
        };
    }

    private static string ToHalfWidth(string text) =>
        string.Concat(text.Select(c => c is >= '！' and <= '～' ? (char)(c - '！' + '!') : c));
}
