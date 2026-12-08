using System.Collections;
using System.Reflection;
using System.Text.Json;
using DeHetWoorden.Client.Services;
using DeHetWoorden.Core.Player;
using Microsoft.Extensions.DependencyInjection;

namespace DeHetWoorden.Tests.Client;

/// <summary>Progress read back from JSON (localStorage or the server) compares its keys ignoring case again.</summary>
public class PlayerStoreTests : ClientTestBase
{
    [Fact]
    public async Task StateFromJson_GetsBackEveryCaseInsensitiveComparer()
    {
        var store = Services.GetRequiredService<PlayerStore>();
        // The collections a new PlayerState creates with StringComparer.OrdinalIgnoreCase (found by reflection,
        // so one added later is checked too). The others, such as Medals, are left as they are.
        var expected = Collections(new PlayerState()).Where(c => IgnoresCase(c.Value)).Select(c => c.Name).ToList();
        var fromJson = JsonSerializer.Deserialize<PlayerState>(JsonSerializer.Serialize(new PlayerState()))!;
        Assert.NotEmpty(expected);
        Assert.Contains(Collections(fromJson), c => expected.Contains(c.Name) && !IgnoresCase(c.Value)); // JSON did lose them

        await store.ReplaceAsync(fromJson);

        var restored = Collections(store.State!).ToDictionary(c => c.Name, c => c.Value);
        Assert.All(expected, name => Assert.True(IgnoresCase(restored[name]), $"{name} compares with case again"));
    }

    /// <summary>Every dictionary and set of PlayerState and its Stats, by name.</summary>
    private static IEnumerable<(string Name, object? Value)> Collections(PlayerState state) =>
        Of(state, nameof(PlayerState)).Concat(Of(state.Stats, nameof(PlayerStats)));

    private static IEnumerable<(string Name, object? Value)> Of(object owner, string prefix) =>
        owner.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType != typeof(string) && typeof(IEnumerable).IsAssignableFrom(p.PropertyType))
            .Select(p => ($"{prefix}.{p.Name}", p.GetValue(owner)));

    private static bool IgnoresCase(object? collection) =>
        collection?.GetType().GetProperty("Comparer")?.GetValue(collection) is var comparer
        && ReferenceEquals(comparer, StringComparer.OrdinalIgnoreCase);
}
