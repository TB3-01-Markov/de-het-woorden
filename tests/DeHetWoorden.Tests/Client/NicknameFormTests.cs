using Bunit;
using DeHetWoorden.Client.Components;

namespace DeHetWoorden.Tests.Client;

/// <summary>The nickname form used by challenges and live games.</summary>
public class NicknameFormTests : ClientTestBase
{
    [Fact]
    public void Submit_SendsWhatWasTyped()
    {
        string? joined = null;
        var form = Render<NicknameForm>(p => p
            .Add(f => f.InitialNickname, "Anna")
            .Add(f => f.ButtonText, "Play")
            .Add(f => f.OnJoin, (string n) => joined = n));
        Assert.Equal("Anna", form.Find("#nick").GetAttribute("value"));

        form.Find("#nick").Change("Bram");
        form.Find("form").Submit();

        Assert.Equal("Bram", joined);
    }

    [Fact]
    public void Suggestion_JoinsWithTheSuggestedNickname()
    {
        string? joined = null;
        var form = Render<NicknameForm>(p => p
            .Add(f => f.InitialNickname, "Anna")
            .Add(f => f.Error, "This nickname is taken.")
            .Add(f => f.Suggestion, "Anna2")
            .Add(f => f.ButtonText, "Play")
            .Add(f => f.OnJoin, (string n) => joined = n));

        Assert.Equal("This nickname is taken.", form.Find(".error").TextContent);
        form.Find("button[type=button]").Click();

        Assert.Equal("Anna2", joined);
        Assert.Equal("Anna2", form.Find("#nick").GetAttribute("value"));
    }

    [Fact]
    public void Busy_DisablesTheButton_AndATypedNicknameSurvivesNewParameters()
    {
        var form = Render<NicknameForm>(p => p.Add(f => f.InitialNickname, "").Add(f => f.ButtonText, "Play"));
        form.Find("#nick").Change("Bram");

        form.Render(p => p.Add(f => f.InitialNickname, "").Add(f => f.Busy, true).Add(f => f.ButtonText, "Play"));

        Assert.True(form.Find("button[type=submit]").HasAttribute("disabled"));
        Assert.Equal("Bram", form.Find("#nick").GetAttribute("value"));
    }
}
