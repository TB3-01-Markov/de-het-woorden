namespace DeHetWoorden.Core.Scoring;

/// <summary>
/// Points for one answer. A wrong answer gives 0 points (never negative).
/// Correct: 10 base + speed bonus (up to 5 for answers under 2 s), multiplied by the
/// streak multiplier, plus 5 if the word had been missed before.
/// </summary>
public static class ScoreCalculator
{
    public const int BasePoints = 10;
    public const int MaxSpeedBonus = 5;
    public const int ComebackBonus = 5;
    public static readonly TimeSpan SpeedBonusWindow = TimeSpan.FromSeconds(2);

    /// <param name="correct">Whether the answer was correct.</param>
    /// <param name="responseTime">Time between showing the word and the answer.</param>
    /// <param name="streak">Correct answers in a row, including this one.</param>
    /// <param name="wasMissedBefore">Whether the player had answered this word wrong before.</param>
    public static int Calculate(bool correct, TimeSpan responseTime, int streak, bool wasMissedBefore)
    {
        if (!correct)
        {
            return 0;
        }

        var points = (BasePoints + SpeedBonus(responseTime)) * StreakMultiplier(streak);
        var total = (int)Math.Round(points, MidpointRounding.AwayFromZero);

        return wasMissedBefore ? total + ComebackBonus : total;
    }

    /// <summary>Linear bonus: 5 at 0 s, 0 at 2 s or slower. A negative time (device clock changed) counts as 0 s.</summary>
    public static int SpeedBonus(TimeSpan responseTime)
    {
        if (responseTime >= SpeedBonusWindow)
        {
            return 0;
        }

        var fractionLeft = 1 - responseTime / SpeedBonusWindow;
        return (int)Math.Ceiling(MaxSpeedBonus * Math.Clamp(fractionLeft, 0, 1));
    }

    public static double StreakMultiplier(int streak) => streak switch
    {
        >= 25 => 2.0,
        >= 10 => 1.5,
        _ => 1.0
    };
}
