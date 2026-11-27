using DeHetWoorden.Api.Data;
using Microsoft.AspNetCore.Identity;

namespace DeHetWoorden.Api;

public static class AuthSetup
{
    public const string AdminPolicy = "Admin";

    /// <summary>
    /// ASP.NET Core Identity with bearer tokens (/api/auth/register, /api/auth/login, …).
    /// The admin is the account whose e-mail is configured in "Admin:Email".
    /// </summary>
    public static void AddAppAuth(this WebApplicationBuilder builder)
    {
        builder.Services.AddAuthentication(IdentityConstants.BearerScheme).AddBearerToken(IdentityConstants.BearerScheme);

        var adminEmail = builder.Configuration["Admin:Email"];
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(AdminPolicy, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(ctx => !string.IsNullOrWhiteSpace(adminEmail)
                                         && string.Equals(ctx.User.Identity?.Name, adminEmail, StringComparison.OrdinalIgnoreCase)));

        builder.Services.AddIdentityCore<IdentityUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddApiEndpoints();
    }
}
