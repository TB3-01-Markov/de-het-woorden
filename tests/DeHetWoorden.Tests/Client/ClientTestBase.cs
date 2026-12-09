using System.Globalization;
using Bunit;
using DeHetWoorden.Client.I18n;
using DeHetWoorden.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace DeHetWoorden.Tests.Client;

/// <summary>
/// Renders client components with the real services. The browser (JavaScript) is simulated by bUnit:
/// localStorage is empty, so every test starts as a first visit. The server is <see cref="FakeServer"/>.
/// </summary>
[Collection(nameof(CultureChangingTests))] // Loc sets the process-wide culture
public abstract class ClientTestBase : BunitContext
{
    private readonly CultureInfo _culture = CultureInfo.DefaultThreadCurrentCulture ?? CultureInfo.CurrentCulture;
    private readonly CultureInfo _uiCulture = CultureInfo.DefaultThreadCurrentUICulture ?? CultureInfo.CurrentUICulture;

    protected ClientTestBase(string language = "en")
    {
        JSInterop.Mode = JSRuntimeMode.Loose; // calls not set up below return defaults (null, false)
        JSInterop.Setup<string?>("dhw.get", "dhw.lang").SetResult(language);
        JSInterop.Setup<string>("dhw.browserLanguage").SetResult("en-GB");

        Services.AddScoped(_ => new HttpClient(Server) { BaseAddress = new Uri("http://localhost/") });
        Services.AddScoped<Browser>();
        Services.AddScoped<PlayerStore>();
        Services.AddScoped<WordService>();
        Services.AddScoped<AuthService>();
        Services.AddScoped<CompetitionApi>();
        Services.AddScoped<AdminApi>();
        Services.AddScoped<Celebrations>();
        Services.AddScoped<CompetitionRewards>();
        Services.AddScoped<ThemeService>();
        Services.AddScoped<Func<ILivePlayerConnection>>(sp => () => NewLiveConnection(sp));
        Services.AddSingleton<TimeProvider>(Clock);
        Services.AddSingleton<Loc>();

        // What Program.cs and MainLayout do before the first page renders.
        Services.GetRequiredService<Loc>().InitializeAsync().GetAwaiter().GetResult();
        Services.GetRequiredService<PlayerStore>().LoadAsync().GetAwaiter().GetResult();
        Services.GetRequiredService<ThemeService>().LoadAsync().GetAwaiter().GetResult();
    }

    protected FakeServer Server { get; } = new();

    /// <summary>The clock of the blitz timer; tests move it forward by hand.</summary>
    protected FakeTimeProvider Clock { get; } = new();

    protected override void Dispose(bool disposing)
    {
        CultureInfo.DefaultThreadCurrentCulture = _culture;
        CultureInfo.DefaultThreadCurrentUICulture = _uiCulture;
        base.Dispose(disposing);
    }

    /// <summary>The live hub connection of the player page: real SignalR (no server, so it fails) unless a test fakes it.</summary>
    protected virtual ILivePlayerConnection NewLiveConnection(IServiceProvider services) =>
        new SignalRLivePlayerConnection(services.GetRequiredService<NavigationManager>());
}
