using DeHetWoorden.Core.Contracts;

namespace DeHetWoorden.Tests;

/// <summary>
/// The names on the wire between the live-game hub and its clients. An app cached in a player's browser
/// may be older than the server for a moment, so these names must not change by accident (e.g. a rename).
/// </summary>
public class LiveProtocolTests
{
    [Fact]
    public void EventNames_AreStable() =>
        Assert.Equal(
            ["State", "Question", "AnswerCount", "Reveal", "Personal", "Finished", "Kicked"],
            [LiveEvents.State, LiveEvents.Question, LiveEvents.AnswerCount, LiveEvents.Reveal, LiveEvents.Personal, LiveEvents.Finished, LiveEvents.Kicked]);

    [Fact]
    public void HubMethodNames_AreStable() =>
        Assert.Equal(
            ["JoinAsHost", "JoinAsPlayer", "Start", "Kick", "Submit"],
            [LiveHubMethods.JoinAsHost, LiveHubMethods.JoinAsPlayer, LiveHubMethods.Start, LiveHubMethods.Kick, LiveHubMethods.Submit]);

    [Fact]
    public void TheHub_ImplementsTheContract() =>
        Assert.True(typeof(ILiveHub).IsAssignableFrom(typeof(DeHetWoorden.Api.Live.LiveHub)));
}
