using System.Text.RegularExpressions;

namespace DeHetWoorden.Core.Competition;

public static partial class Nicknames
{
    public const int MinLength = 2;
    public const int MaxLength = 16;

    // Kept short on purpose; a basic filter, not moderation.
    // Matched anywhere in the nickname:
    private static readonly string[] BlockedAnywhere =
    [
        "fuck", "shit", "bitch", "cunt", "nigger", "hitler", "klootzak", "kanker", "mongool", "flikker"
    ];

    // Matched only as a separate word, because they occur inside normal words or names (Lulu, hoera, catering):
    private static readonly string[] BlockedWholeWord = ["kut", "lul", "hoer", "nazi", "tering"];

    public static string Normalize(string? nickname) =>
        Spaces().Replace(nickname ?? string.Empty, " ").Trim();

    /// <summary>Returns an error code (<see cref="Contracts.ErrorCodes"/>), or null when the nickname is fine.</summary>
    public static string? Validate(string? nickname)
    {
        var nick = Normalize(nickname);
        if (nick.Length < MinLength || nick.Length > MaxLength)
        {
            return Contracts.ErrorCodes.NicknameLength;
        }

        if (ContainsBlockedWord(nick))
        {
            return Contracts.ErrorCodes.NicknameBlocked;
        }

        return null;
    }

    private static bool ContainsBlockedWord(string nick)
    {
        var lower = new string(nick.ToLowerInvariant().Select(c => c switch
        {
            '0' => 'o',
            '1' => 'i',
            '3' => 'e',
            '4' => 'a',
            '5' => 's',
            '@' => 'a',
            '$' => 's',
            _ => c
        }).ToArray());

        var tokens = NonLetters().Split(lower).Where(t => t.Length > 0).ToList();
        var compact = string.Concat(tokens);
        return BlockedAnywhere.Any(compact.Contains) || BlockedWholeWord.Any(tokens.Contains);
    }

    [GeneratedRegex(@"[^\p{L}]+")]
    private static partial Regex NonLetters();

    public static bool IsTaken(string nickname, IEnumerable<string> taken) =>
        taken.Any(t => string.Equals(t, nickname, StringComparison.OrdinalIgnoreCase));

    /// <summary>"Kostia" → "Kostia 2", "Kostia 3", … — the first free variant.</summary>
    public static string Suggest(string nickname, IEnumerable<string> taken)
    {
        var used = taken.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var nick = Normalize(nickname);
        for (var n = 2; ; n++)
        {
            var suffix = " " + n;
            var stem = nick.Length + suffix.Length > MaxLength ? nick[..(MaxLength - suffix.Length)].TrimEnd() : nick;
            var candidate = stem + suffix;
            if (!used.Contains(candidate))
            {
                return candidate;
            }
        }
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
