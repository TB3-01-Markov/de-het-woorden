using System.Reflection;

namespace DeHetWoorden.Core.Words;

/// <summary>The starter word list shipped with the app (Data/words.csv, embedded).</summary>
public static class DefaultWords
{
    private static readonly Lazy<IReadOnlyList<Word>> Cached = new(Load);

    public static IReadOnlyList<Word> All => Cached.Value;

    public static string ReadCsv()
    {
        using var stream = typeof(DefaultWords).Assembly.GetManifestResourceStream("DeHetWoorden.Core.words.csv")
            ?? throw new InvalidOperationException("Embedded word list not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static IReadOnlyList<Word> Load() => WordCsvParser.Parse(ReadCsv());
}
