using DeHetWoorden.Client.Services;
using DeHetWoorden.Core.Contracts;
using DeHetWoorden.Core.Training;

namespace DeHetWoorden.Tests.Client;

/// <summary>Keys stored on players' devices, protocol names and trainer links keep their exact format.</summary>
public class RoomKeysAndLinksTests
{
    [Fact]
    public void RoomKeys_KeepTheirStoredFormat()
    {
        Assert.Equal("c:HET-1234", RoomKeys.ChallengeHost("HET-1234"));
        Assert.Equal("l:HET-1234", RoomKeys.LiveHost("HET-1234"));
        Assert.Equal("HET-1234", RoomKeys.ChallengeMembership("HET-1234"));
        Assert.Equal("live:HET-1234", RoomKeys.LiveMembership("HET-1234"));
    }

    [Fact]
    public void ProtocolNames_DoNotChange()
    {
        Assert.Equal("X-Host-Token", Protocol.HostTokenHeader);
        Assert.Equal("hubs/live", Protocol.LiveHubPath);
    }

    [Theory]
    [InlineData(TrainingMode.Quick, null, "train/quick")]
    [InlineData(TrainingMode.Blitz, null, "train/blitz")]
    [InlineData(TrainingMode.Mistakes, null, "train/mistakes")]
    [InlineData(TrainingMode.Sentences, null, "train/sentences")]
    [InlineData(TrainingMode.Topic, "Eten & drinken", "train/topic?filter=Eten%20%26%20drinken")]
    [InlineData(TrainingMode.Rule, "-je", "train/rule?filter=-je")]
    public void TrainingLinks_KeepTheRoutes(TrainingMode mode, string? filter, string expected) =>
        Assert.Equal(expected, TrainingLinks.For(mode, filter));

    [Fact]
    public void EveryMode_IsReadBackByTheTrainer()
    {
        foreach (var mode in Enum.GetValues<TrainingMode>())
        {
            // Train.razor: Enum.TryParse<TrainingMode>(Mode, ignoreCase: true, …)
            Assert.True(Enum.TryParse<TrainingMode>(TrainingLinks.Route(mode), ignoreCase: true, out var back));
            Assert.Equal(mode, back);
        }
    }
}
