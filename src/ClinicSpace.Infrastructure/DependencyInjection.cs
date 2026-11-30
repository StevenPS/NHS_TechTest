using ClinicSpace.Domain.Auth;
using ClinicSpace.Domain.Email;
using ClinicSpace.Domain.Health;
using ClinicSpace.Domain.Locations;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Email;
using ClinicSpace.Infrastructure.Health;
using ClinicSpace.Infrastructure.Identity;
using ClinicSpace.Infrastructure.Locations;
using ClinicSpace.Infrastructure.Persistence;
using ClinicSpace.Infrastructure.Requests;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ClinicSpace.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "DefaultConnection";
    public const string AuthCookieName = ".ClinicSpace.Auth";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // The connection string is resolved lazily so test hosts can swap the provider
        // without needing a SQL Server connection string.
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AuditInterceptor>();

        services.AddDbContext<AppDbContext>((provider, options) =>
            options
                .UseSqlServer(
                    configuration.GetConnectionString(ConnectionStringName)
                    ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured."))
                .AddInterceptors(provider.GetRequiredService<AuditInterceptor>()));

        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<ILocationService, LocationService>();
        services.AddScoped<LocationDevDataSeeder>();
        services.AddScoped<IRequestService, RequestService>();
        services.AddScoped<IAdminRequestService, AdminRequestService>();

        services.Configure<FileEmailSenderOptions>(configuration.GetSection(FileEmailSenderOptions.SectionName));
        services.AddSingleton<IEmailSender, FileEmailSender>();

        services.AddClinicSpaceIdentity();

        services.ConfigureApplicationCookie(options =>
        {
            // Identity's defaults: 14 days, sliding.
            options.Cookie.Name = AuthCookieName;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;

            // An API answers with status codes; the SPA decides where to send the user.
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        return services;
    }

    /// <summary>
    /// Identity (users, roles, sign-in) and the auth services. Separate from <see cref="AddInfrastructure"/>
    /// so tests can build the same Identity setup over their own database.
    /// </summary>
    public static IServiceCollection AddClinicSpaceIdentity(this IServiceCollection services)
    {
        // Identity's default password policy; no self-registration, so users only come from the seeder.
        services.AddIdentity<AppUser, IdentityRole>(options => options.User.RequireUniqueEmail = true)
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<DevDataSeeder>();

        return services;
    }
}
