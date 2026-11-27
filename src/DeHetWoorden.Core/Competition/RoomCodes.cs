namespace DeHetWoorden.Core.Competition;

/// <summary>Short, readable room codes such as HET-4821 or DE-0937.</summary>
public static class RoomCodes
{
    public static string Generate(Random random, Func<string, bool> exists)
    {
        for (var attempt = 0; attempt < 1000; attempt++)
        {
            var prefix = random.Next(2) == 0 ? "DE" : "HET";
            var code = $"{prefix}-{random.Next(10_000):D4}";
            if (!exists(code))
            {
                return code;
            }
        }

        throw new InvalidOperationException("Could not generate a free room code.");
    }

    public static string Normalize(string code) => code.Trim().ToUpperInvariant();
}
