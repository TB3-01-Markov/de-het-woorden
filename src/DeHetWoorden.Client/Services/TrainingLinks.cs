using DeHetWoorden.Core.Training;

namespace DeHetWoorden.Client.Services;

/// <summary>Links to the trainer, built from the mode: "train/blitz", "train/topic?filter=…" (the Train page reads them back).</summary>
public static class TrainingLinks
{
    public static string For(TrainingMode mode, string? filter = null)
    {
        var path = "train/" + Route(mode);
        return filter is null ? path : $"{path}?filter={Uri.EscapeDataString(filter)}";
    }

    /// <summary>The route segment of a mode: its name in lower case.</summary>
    public static string Route(TrainingMode mode) => mode.ToString().ToLowerInvariant();
}
