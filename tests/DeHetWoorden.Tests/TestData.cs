using DeHetWoorden.Core.Words;

namespace DeHetWoorden.Tests;

internal static class TestData
{
    public static readonly DateTime Now = new(2026, 11, 27, 10, 0, 0);

    public static Word De(string text, string? topic = null, string? rule = null) => new(text, Article.De, text, null, topic, rule);
    public static Word Het(string text, string? topic = null, string? rule = null) => new(text, Article.Het, text, null, topic, rule);

    public static List<Word> Words(int count) =>
        Enumerable.Range(1, count).Select(i => i % 2 == 0 ? De($"de{i}") : Het($"het{i}")).ToList();
}
