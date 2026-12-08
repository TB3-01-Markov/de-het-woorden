using System.Globalization;
using System.Reflection;

namespace DeHetWoorden.Client.Services;

/// <summary>
/// The date of the release build, written into the assembly by DeHetWoorden.Client.csproj.
/// The host builds from the uploaded source without the .git folder, so there is no commit to show, only the date.
/// </summary>
public static class BuildInfo
{
    public static DateOnly? Date { get; } = Parse(typeof(BuildInfo).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(a => a.Key == "BuildDate")?.Value);

    /// <summary>Null for local (Debug) builds, which carry no date.</summary>
    public static DateOnly? Parse(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
}
