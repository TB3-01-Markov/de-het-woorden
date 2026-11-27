using DeHetWoorden.Core.Player;
using static DeHetWoorden.Tests.TestData;

namespace DeHetWoorden.Tests;

public class ProgressMergerTests
{
    [Fact]
    public void LatestAnswerPerWordWins_AndCountersTakeMaximum()
    {
        var laptop = new PlayerState { TotalScore = 300 };
        laptop.ProgressFor("huis").RecordAnswer(true, Now);
        laptop.ProgressFor("deur").RecordAnswer(true, Now.AddHours(2));
        laptop.Medals["vuurvogel"] = 2;
        laptop.Stats.BestStreak = 50;

        var phone = new PlayerState { TotalScore = 500 };
        phone.ProgressFor("huis").RecordAnswer(false, Now.AddHours(1));
        phone.ProgressFor("deur").RecordAnswer(false, Now);
        phone.Medals["foutloos"] = 1;
        phone.Stats.ScoredRooms.Add("DE-0001");

        var merged = ProgressMerger.Merge(laptop, phone);

        Assert.Equal(laptop.PlayerId, merged.PlayerId);
        Assert.Equal(500, merged.TotalScore);
        Assert.Equal(1, merged.Words["huis"].Box); // phone answered later
        Assert.Equal(2, merged.Words["deur"].Box); // laptop answered later
        Assert.Equal(2, merged.Medals["vuurvogel"]);
        Assert.Equal(1, merged.Medals["foutloos"]);
        Assert.Equal(50, merged.Stats.BestStreak);
        Assert.Contains("DE-0001", merged.Stats.ScoredRooms);
    }
}
