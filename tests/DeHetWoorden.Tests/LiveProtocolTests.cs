using DeHetWoorden.Core.Contracts;

namespace DeHetWoorden.Tests;

/// <summary>
/// The live-game protocol on the wire: names, parameter types and result types of the hub methods and events.
/// An app cached in a player's browser may be older than the server, so none of this may change by accident.
/// A change means a new method with a new name, and the old one kept for a while.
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
            ["HostJoin", "HostStart", "HostKick", "JoinAsPlayer", "Submit", "JoinAsHost", "Start", "Kick"],
            [LiveHubMethods.HostJoin, LiveHubMethods.HostStart, LiveHubMethods.HostKick, LiveHubMethods.JoinAsPlayer, LiveHubMethods.Submit,
             LiveHubMethods.JoinAsHost, LiveHubMethods.Start, LiveHubMethods.Kick]);

    [Fact]
    public void HubMethods_KeepTheirParametersAndResults() =>
        Assert.Equal(
            [
                "HostJoin(String, String) -> Task<LiveHostResult>",
                "HostStart(String, String) -> Task<LiveHostResult>",
                "HostKick(String, String, Guid) -> Task<LiveHostResult>",
                "JoinAsPlayer(String, Guid, String, Int32) -> Task<LiveJoinResult>",
                "Submit(String, Article) -> Task<Boolean>",
                "JoinAsHost(String, String) -> Task<LiveState>",
                "Start(String, String) -> Task",
                "Kick(String, String, Guid) -> Task",
            ],
            Signatures(typeof(ILiveHub)));

    [Fact]
    public void Events_KeepTheirParameters() =>
        Assert.Equal(
            [
                "State(LiveState) -> Task",
                "Question(LiveQuestion) -> Task",
                "AnswerCount(Int32, Int32) -> Task",
                "Reveal(LiveReveal) -> Task",
                "Personal(LivePersonalResult) -> Task",
                "Finished(IReadOnlyList<LeaderboardEntry>) -> Task",
                "Kicked() -> Task",
            ],
            Signatures(typeof(ILiveClient)));

    [Fact]
    public void TheHub_ImplementsTheContract() =>
        Assert.True(typeof(ILiveHub).IsAssignableFrom(typeof(DeHetWoorden.Api.Live.LiveHub)));

    private static List<string> Signatures(Type contract) =>
        contract.GetMethods()
            .OrderBy(m => m.MetadataToken) // declaration order
            .Select(m => $"{m.Name}({string.Join(", ", m.GetParameters().Select(p => Name(p.ParameterType)))}) -> {Name(m.ReturnType)}")
            .ToList();

    private static string Name(Type type) =>
        type.IsGenericType
            ? $"{type.Name[..type.Name.IndexOf('`', StringComparison.Ordinal)]}<{string.Join(", ", type.GetGenericArguments().Select(Name))}>"
            : type.Name;
}
