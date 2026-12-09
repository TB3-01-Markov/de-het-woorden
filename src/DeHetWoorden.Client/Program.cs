using DeHetWoorden.Client;
using DeHetWoorden.Client.I18n;
using DeHetWoorden.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<Browser>();
builder.Services.AddScoped<PlayerStore>();
builder.Services.AddScoped<WordService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<CompetitionApi>();
builder.Services.AddScoped<AdminApi>();
builder.Services.AddScoped<Celebrations>();
builder.Services.AddScoped<CompetitionRewards>();
builder.Services.AddScoped<ThemeService>();
builder.Services.AddScoped<Func<ILivePlayerConnection>>(sp => () => new SignalRLivePlayerConnection(sp.GetRequiredService<NavigationManager>()));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Loc>();

var host = builder.Build();
await host.Services.GetRequiredService<Loc>().InitializeAsync(); // language + culture before the first render
await host.Services.GetRequiredService<ThemeService>().LoadAsync(); // which theme the menu shows as chosen
await host.RunAsync();
