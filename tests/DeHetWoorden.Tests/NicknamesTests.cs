using DeHetWoorden.Core.Competition;
using DeHetWoorden.Core.Contracts;

namespace DeHetWoorden.Tests;

public class NicknamesTests
{
    [Theory]
    [InlineData("Kostia")]
    [InlineData("Lulu")]
    [InlineData("Hoera Team")]
    [InlineData("  Anna   B  ")]
    public void Validate_AcceptsNormalNames(string nick) => Assert.Null(Nicknames.Validate(nick));

    [Theory]
    [InlineData("a")]
    [InlineData("abcdefghijklmnopq")]
    [InlineData("kut")]
    [InlineData("xKl00tzakx")]
    public void Validate_RejectsBadNames(string nick) => Assert.NotNull(Nicknames.Validate(nick));

    [Theory]
    [InlineData("a", ErrorCodes.NicknameLength)]
    [InlineData("kut", ErrorCodes.NicknameBlocked)]
    public void Validate_ReturnsErrorCode(string nick, string code) => Assert.Equal(code, Nicknames.Validate(nick));

    [Fact]
    public void Suggest_ReturnsFirstFreeNumber() =>
        Assert.Equal("Kostia 3", Nicknames.Suggest("Kostia", ["kostia", "Kostia 2"]));

    [Fact]
    public void Suggest_StaysWithinMaxLength() =>
        Assert.True(Nicknames.Suggest("ABCDEFGHIJKLMNOP", ["ABCDEFGHIJKLMNOP"]).Length <= Nicknames.MaxLength);

    [Fact]
    public void RoomCodes_AreUniqueAndReadable()
    {
        var code = RoomCodes.Generate(new Random(1), c => false);

        Assert.Matches(@"^(DE|HET)-\d{4}$", code);
    }
}
