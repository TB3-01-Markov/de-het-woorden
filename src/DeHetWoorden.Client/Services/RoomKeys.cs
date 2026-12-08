using System.Globalization;

namespace DeHetWoorden.Client.Services;

/// <summary>
/// Keys of room entries saved in the browser: host tokens (dhw.hosts), memberships (dhw.rooms) and points
/// already counted (dhw.player). A challenge and a live game can have the same code, so each kind has its
/// own prefix. These keys are stored on players' devices already: never change their format.
/// </summary>
public static class RoomKeys
{
    private const string ChallengePrefix = "c:";
    private const string LivePrefix = "l:";
    private const string LiveMembershipPrefix = "live:";

    public static string ChallengeHost(string code) => ChallengePrefix + code;

    public static string LiveHost(string code) => LivePrefix + code;

    /// <summary>A challenge membership is saved under the code alone.</summary>
    public static string ChallengeMembership(string code) => code;

    public static string LiveMembership(string code) => LiveMembershipPrefix + code;

    /// <summary>Challenge codes are reused after a room expires, so the expiry time makes the key unique.</summary>
    public static string ChallengeReward(string code, DateTime expiresAt) =>
        $"{ChallengePrefix}{code}:{expiresAt.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture)}";

    /// <summary>A live game lives for a few hours, so the day makes the key unique.</summary>
    public static string LiveReward(string code, DateTime day) =>
        $"{LivePrefix}{code}:{day.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}";
}
