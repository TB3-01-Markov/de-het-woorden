using DeHetWoorden.Api.Data;
using DeHetWoorden.Core.Contracts;
using Microsoft.AspNetCore.Identity;

namespace DeHetWoorden.Api;

public static class AuthSetup
{
    public const string AdminPolicy = "Admin";
    public const string AdminRole = "Admin";

    /// <summary>
    /// ASP.NET Core Identity with bearer tokens (/api/auth/register, /api/auth/login, …).
    /// Admin rights come from the Admin role, which <see cref="AdminSeeder"/> gives only to the
    /// account configured in Admin:Email / Admin:Password.
    /// </summary>
    public static void AddAppAuth(this WebApplicationBuilder builder)
    {
        builder.Services.AddAuthentication(IdentityConstants.BearerScheme).AddBearerToken(IdentityConstants.BearerScheme);

        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(AdminPolicy, policy => policy.RequireAuthenticatedUser().RequireRole(AdminRole));

        builder.Services.AddIdentityCore<IdentityUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = AccountRules.MinPasswordLength;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddApiEndpoints();
    }
}
