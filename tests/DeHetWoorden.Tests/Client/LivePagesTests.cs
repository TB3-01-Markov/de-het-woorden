using Bunit;
using DeHetWoorden.Client.Pages;

namespace DeHetWoorden.Tests.Client;

public class LivePagesTests : ClientTestBase
{
    [Fact]
    public void HostPage_WithoutTheHostToken_SaysOnlyTheCreatorCanRunIt() =>
        Assert.Equal("Only the device that created this game can host it.",
            Render<LiveHost>(p => p.Add(c => c.Code, "HET-1234")).WaitForElement("p.error").TextContent.Trim());

    [Fact]
    public void PlayerPage_WithoutAConnection_SaysTheInternetIsNeeded()
    {
        // No server runs in the test, so the SignalR connection fails.
        var page = Render<LivePlay>(p => p.Add(c => c.Code, "HET-1234"));

        page.WaitForAssertion(() => Assert.Contains("Live games need the internet", page.Markup), TimeSpan.FromSeconds(10));
    }
}
