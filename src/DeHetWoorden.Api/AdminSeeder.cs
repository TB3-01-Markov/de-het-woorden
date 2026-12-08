using Microsoft.AspNetCore.Identity;

namespace DeHetWoorden.Api;

/// <summary>
/// Creates the administrator account at startup from configuration (Admin:Email, Admin:Password,
/// e.g. user-secrets locally or environment variables Admin__Email / Admin__Password on the host).
/// Because the account exists before anyone can register, nobody else can claim the admin e-mail.
/// Without both settings there is no admin at all.
/// </summary>
public static partial class AdminSeeder
{
    public static async Task EnsureAdminAsync(IServiceProvider services)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AdminSeeder));

        if (!await roles.RoleExistsAsync(AuthSetup.AdminRole))
        {
            await roles.CreateAsync(new IdentityRole(AuthSetup.AdminRole));
        }

        var email = configuration["Admin:Email"]?.Trim();
        var password = configuration["Admin:Password"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            await RemoveAdminRoleExceptAsync(users, keepUserId: null);
            LogAdminDisabled(logger);
            return;
        }

        var admin = await users.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var created = await users.CreateAsync(admin, password);
            if (!created.Succeeded)
            {
                await RemoveAdminRoleExceptAsync(users, keepUserId: null);
                LogCreateFailed(logger, Describe(created));
                return;
            }
        }
        else if (!await users.CheckPasswordAsync(admin, password))
        {
            // The configured password always wins. This also locks out anyone who registered the
            // admin e-mail before it was configured (their sessions end with the security stamp change).
            await users.RemovePasswordAsync(admin);
            var reset = await users.AddPasswordAsync(admin, password);
            if (!reset.Succeeded)
            {
                await RemoveAdminRoleExceptAsync(users, keepUserId: null);
                LogPasswordFailed(logger, Describe(reset));
                return;
            }
        }

        if (!await users.IsInRoleAsync(admin, AuthSetup.AdminRole))
        {
            await users.AddToRoleAsync(admin, AuthSetup.AdminRole);
        }

        await RemoveAdminRoleExceptAsync(users, admin.Id);
    }

    /// <summary>Only the configured account may be admin (e.g. after Admin:Email changed).</summary>
    private static async Task RemoveAdminRoleExceptAsync(UserManager<IdentityUser> users, string? keepUserId)
    {
        foreach (var user in await users.GetUsersInRoleAsync(AuthSetup.AdminRole))
        {
            if (user.Id != keepUserId)
            {
                await users.RemoveFromRoleAsync(user, AuthSetup.AdminRole);
            }
        }
    }

    private static string Describe(IdentityResult result) => string.Join(" ", result.Errors.Select(e => e.Description));

    [LoggerMessage(Level = LogLevel.Information, Message = "Admin:Email or Admin:Password is not set: the admin page is disabled.")]
    private static partial void LogAdminDisabled(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not create the admin account: {Errors}")]
    private static partial void LogCreateFailed(ILogger logger, string errors);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not set the admin password: {Errors}")]
    private static partial void LogPasswordFailed(ILogger logger, string errors);
}
