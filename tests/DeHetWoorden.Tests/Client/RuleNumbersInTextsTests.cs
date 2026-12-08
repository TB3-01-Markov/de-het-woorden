using System.Globalization;
using DeHetWoorden.Client.I18n;
using DeHetWoorden.Core.Achievements;
using DeHetWoorden.Core.Competition;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Training;
using Microsoft.Extensions.DependencyInjection;

namespace DeHetWoorden.Tests.Client;

/// <summary>
/// Numbers from the game rules (50 players, 2–16 characters, 20 words, 60 seconds…) come from the constants,
/// so changing a rule changes every text in every language.
/// </summary>
public class RuleNumbersInTextsTests : ClientTestBase
{
    public static TheoryData<string> Languages => [.. Loc.Languages.Select(l => l.Code)];

    [Theory]
    [MemberData(nameof(Languages))]
    public async Task GameFull_NamesMaxPlayers(string language)
    {
        var loc = await InAsync(language);

        Assert.Contains(Number(LiveGame.MaxPlayers), loc.ErrorCode(ErrorCodes.GameFull), StringComparison.Ordinal);
        Assert.Contains(Number(LiveGame.MaxPlayers), loc.Error(ApiError.For(ErrorCodes.GameFull)), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public async Task OtherTexts_NameTheirRules(string language)
    {
        var loc = await InAsync(language);

        var nickname = loc.Error(ApiError.For(ErrorCodes.NicknameLength))!;
        Assert.Contains(Number(Nicknames.MinLength), nickname, StringComparison.Ordinal);
        Assert.Contains(Number(Nicknames.MaxLength), nickname, StringComparison.Ordinal);
        Assert.Contains(Number(SessionPlanner.DefaultSessionSize), loc.Plural("home.train20", SessionPlanner.DefaultSessionSize), StringComparison.Ordinal);
        Assert.Contains(Number(SessionPlanner.BlitzSeconds), loc.BlitzTime, StringComparison.Ordinal);
        Assert.Contains(Number(AccountRules.MinPasswordLength), loc.Plural("account.passwordHint", AccountRules.MinPasswordLength), StringComparison.Ordinal);
        Assert.Contains(Number(SessionPlanner.DefaultSessionSize), loc.MedalDescription(Medals.Find("foutloos")!, 1), StringComparison.Ordinal);
        Assert.Contains(Number(SessionPlanner.BlitzSeconds), loc.MedalDescription(Medals.Find("bliksem")!, 1), StringComparison.Ordinal);
        Assert.Contains(Number(TrainingSession.EarlyBirdHour), loc.MedalDescription(Medals.Find("vroegevogel")!, 1), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Texts_FollowANewValue()
    {
        var loc = await InAsync("ru");

        Assert.Equal("Игра заполнена (21 игрок).", loc.Plural("err.game_full", 21));
        Assert.Equal("Используйте от 3 до 24 символов.", loc.Plural("err.nickname_length", 24, 3));
        Assert.Equal("за 90 секунд", loc.Plural("train.blitzTime", 90));
    }

    private async Task<Loc> InAsync(string language)
    {
        var loc = Services.GetRequiredService<Loc>();
        await loc.SetLanguageAsync(language);
        return loc;
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
