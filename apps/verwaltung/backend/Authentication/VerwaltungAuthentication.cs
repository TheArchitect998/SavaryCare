using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

namespace Savary.Verwaltung.Authentication;

public static class VerwaltungAuthentication
{
    private static readonly TimeSpan AuthenticationClockSkew = TimeSpan.FromSeconds(5);

    public static IServiceCollection AddVerwaltungAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var keyRingPath = configuration["DataProtection:KeyRingPath"]
            ?? Path.Combine(AppContext.BaseDirectory, "data-protection");
        var cookieSecurePolicy = environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        services.AddDataProtection()
            .SetApplicationName("Savary.Verwaltung")
            .PersistKeysToFileSystem(new DirectoryInfo(keyRingPath));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ITicketStore>(provider =>
            new PostgresTicketStore(
                provider.GetRequiredService<NpgsqlDataSource>(),
                provider.GetRequiredService<IDataProtectionProvider>()
                    .CreateProtector("Savary.Verwaltung.AuthenticationTicket.v1"),
                provider.GetRequiredService<ILogger<PostgresTicketStore>>(),
                provider.GetRequiredService<TimeProvider>()));

        services.AddAntiforgery(options =>
        {
            options.HeaderName = AuthenticationConstants.AntiforgeryHeaderName;
            options.Cookie.Name = "Savary.Verwaltung.Antiforgery";
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = cookieSecurePolicy;
        });

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = AuthenticationConstants.CookieScheme;
                options.DefaultSignInScheme = AuthenticationConstants.CookieScheme;
                options.DefaultChallengeScheme = AuthenticationConstants.CookieScheme;
                options.DefaultSignOutScheme = AuthenticationConstants.OpenIdConnectScheme;
            })
            .AddCookie(AuthenticationConstants.CookieScheme, options =>
            {
                var sessionSettings = SessionSettings.Load(configuration);
                options.Cookie.Name = AuthenticationConstants.CookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = cookieSecurePolicy;
                options.ExpireTimeSpan = sessionSettings.IdleTimeout;
                options.SlidingExpiration = true;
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
                options.Events.OnCheckSlidingExpiration = context =>
                {
                    if (string.Equals(context.Request.Path.Value, "/auth/session", StringComparison.Ordinal))
                    {
                        context.ShouldRenew = false;
                    }

                    return Task.CompletedTask;
                };
            })
            .AddOpenIdConnect(AuthenticationConstants.OpenIdConnectScheme, options =>
            {
                var oidcSettings = OidcSettings.Load(configuration, environment);
                var sessionSettings = SessionSettings.Load(configuration);
                options.Authority = oidcSettings.Issuer;
                options.MetadataAddress = oidcSettings.MetadataAddress;
                options.RequireHttpsMetadata = oidcSettings.MetadataAddress.StartsWith(
                    "https://",
                    StringComparison.OrdinalIgnoreCase);
                options.ClientId = oidcSettings.ClientId;
                options.ClientSecret = oidcSettings.ClientSecret;
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.UsePkce = true;
                options.SaveTokens = true;
                options.GetClaimsFromUserInfoEndpoint = false;
                options.MapInboundClaims = false;
                options.CallbackPath = AuthenticationConstants.CallbackPath;
                options.SignedOutCallbackPath = AuthenticationConstants.SignedOutCallbackPath;
                options.SignedOutRedirectUri = "/";
                options.CorrelationCookie.SecurePolicy = cookieSecurePolicy;
                options.CorrelationCookie.SameSite = SameSiteMode.Lax;
                options.NonceCookie.SecurePolicy = cookieSecurePolicy;
                options.NonceCookie.SameSite = SameSiteMode.Lax;
                options.Scope.Clear();
                options.Scope.Add("openid");
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = oidcSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = oidcSettings.ClientId,
                    ValidateLifetime = true
                };
                options.Events = new OpenIdConnectEvents
                {
                    OnRedirectToIdentityProvider = async context =>
                    {
                        OpenIdConnectConfiguration discovery;
                        try
                        {
                            discovery = await GetDiscoveryConfigurationAsync(
                                context.Options,
                                context.HttpContext.RequestAborted);
                        }
                        catch (HttpRequestException)
                        {
                            context.Response.Redirect(AuthenticationConstants.ProviderUnavailableRedirectUri);
                            context.HandleResponse();
                            return;
                        }
                        catch (TaskCanceledException) when (
                            !context.HttpContext.RequestAborted.IsCancellationRequested)
                        {
                            context.Response.Redirect(AuthenticationConstants.ProviderUnavailableRedirectUri);
                            context.HandleResponse();
                            return;
                        }

                        if (!string.Equals(discovery.Issuer, oidcSettings.Issuer, StringComparison.Ordinal))
                        {
                            context.Response.Redirect(AuthenticationConstants.ProviderUnavailableRedirectUri);
                            context.HandleResponse();
                            return;
                        }

                        if (string.IsNullOrEmpty(discovery.EndSessionEndpoint))
                        {
                            context.Response.Redirect(AuthenticationConstants.ProviderUnavailableRedirectUri);
                            context.HandleResponse();
                            return;
                        }

                        var now = context.HttpContext.RequestServices
                            .GetRequiredService<TimeProvider>()
                            .GetUtcNow();
                        context.Properties.Items[AuthenticationConstants.LoginStartedAt] =
                            now.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
                        context.ProtocolMessage.Prompt = "login";
                        context.ProtocolMessage.SetParameter("max_age", "0");
                    },
                    OnRedirectToIdentityProviderForSignOut = async context =>
                    {
                        OpenIdConnectConfiguration discovery;
                        try
                        {
                            discovery = await GetDiscoveryConfigurationAsync(
                                context.Options,
                                context.HttpContext.RequestAborted);
                        }
                        catch (HttpRequestException)
                        {
                            context.Response.Redirect(AuthenticationConstants.ProviderUnavailableRedirectUri);
                            context.HandleResponse();
                            return;
                        }
                        catch (TaskCanceledException) when (
                            !context.HttpContext.RequestAborted.IsCancellationRequested)
                        {
                            context.Response.Redirect(AuthenticationConstants.ProviderUnavailableRedirectUri);
                            context.HandleResponse();
                            return;
                        }

                        if (!string.Equals(discovery.Issuer, oidcSettings.Issuer, StringComparison.Ordinal) ||
                            string.IsNullOrEmpty(discovery.EndSessionEndpoint))
                        {
                            context.Response.Redirect(AuthenticationConstants.ProviderUnavailableRedirectUri);
                            context.HandleResponse();
                        }
                    },
                    OnTokenValidated = context =>
                    {
                        if (context.Properties is null || context.Principal is null)
                        {
                            context.Fail("OIDC-Anmeldung ohne gueltigen Sitzungsstatus.");
                            return Task.CompletedTask;
                        }

                        context.Properties.Items.TryGetValue(AuthenticationConstants.LoginStartedAt, out var loginStartedAtValue);
                        if (!long.TryParse(
                                loginStartedAtValue,
                                NumberStyles.Integer,
                                CultureInfo.InvariantCulture,
                                out var loginStartedAtMilliseconds))
                        {
                            context.Fail("OIDC-Anmeldung ohne gueltigen Anmeldezeitpunkt.");
                            return Task.CompletedTask;
                        }

                        var authTimeClaim = context.Principal.FindFirst("auth_time")?.Value;
                        if (!long.TryParse(authTimeClaim, NumberStyles.Integer, CultureInfo.InvariantCulture, out var authTimeSeconds))
                        {
                            context.Fail("Der OIDC-Anbieter hat keinen gueltigen auth_time-Claim geliefert.");
                            return Task.CompletedTask;
                        }

                        var authTime = DateTimeOffset.FromUnixTimeSeconds(authTimeSeconds);
                        var loginStartedAt = DateTimeOffset.FromUnixTimeMilliseconds(loginStartedAtMilliseconds);
                        var now = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
                        if (authTime < loginStartedAt - AuthenticationClockSkew ||
                            authTime > now + AuthenticationClockSkew)
                        {
                            context.Fail("Die OIDC-Anmeldung wurde nicht in dieser Anmeldeanforderung bestaetigt.");
                            return Task.CompletedTask;
                        }

                        context.Properties.Items[AuthenticationConstants.AbsoluteExpiresAt] =
                            authTime.Add(sessionSettings.MaximumSessionDuration)
                                .ToUnixTimeMilliseconds()
                                .ToString(CultureInfo.InvariantCulture);
                        return Task.CompletedTask;
                    },
                    OnRemoteFailure = context =>
                    {
                        context.Response.Redirect(AuthenticationConstants.CallbackErrorRedirectUri);
                        context.HandleResponse();
                        return Task.CompletedTask;
                    },
                    OnAuthenticationFailed = context =>
                    {
                        context.Response.Redirect(AuthenticationConstants.CallbackErrorRedirectUri);
                        context.HandleResponse();
                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization();
        services.AddOptions<CookieAuthenticationOptions>(AuthenticationConstants.CookieScheme)
            .Configure<ITicketStore>((options, ticketStore) => options.SessionStore = ticketStore);

        return services;
    }

    private static async Task<OpenIdConnectConfiguration> GetDiscoveryConfigurationAsync(
        OpenIdConnectOptions options,
        CancellationToken cancellationToken)
    {
        if (options.Configuration is not null)
        {
            return options.Configuration;
        }

        if (options.ConfigurationManager is null)
        {
            throw new InvalidOperationException("Die OIDC-Discovery ist nicht konfiguriert.");
        }

        return await options.ConfigurationManager.GetConfigurationAsync(cancellationToken);
    }
}

internal sealed record OidcSettings(
    string Issuer,
    string MetadataAddress,
    string ClientId,
    string ClientSecret)
{
    public static OidcSettings Load(IConfiguration configuration, IWebHostEnvironment environment)
    {
        static string Required(IConfiguration configuration, string key) =>
            !string.IsNullOrWhiteSpace(configuration[key])
                ? configuration[key]!
                : throw new InvalidOperationException($"Die Konfiguration {key} fehlt.");

        var issuer = Required(configuration, "Authentication:Oidc:Issuer");
        var metadataAddress = Required(configuration, "Authentication:Oidc:MetadataAddress");
        var issuerUri = new Uri(issuer, UriKind.Absolute);
        var metadataUri = new Uri(metadataAddress, UriKind.Absolute);

        static bool IsAllowedHttp(Uri uri, IWebHostEnvironment environment) =>
            environment.IsDevelopment() &&
            (uri.IsLoopback || string.Equals(uri.Host, "pocket-id", StringComparison.Ordinal));

        if (issuerUri.Scheme != Uri.UriSchemeHttps && !IsAllowedHttp(issuerUri, environment))
        {
            throw new InvalidOperationException("Der OIDC-Issuer muss HTTPS verwenden.");
        }

        if (metadataUri.Scheme != Uri.UriSchemeHttps && !IsAllowedHttp(metadataUri, environment))
        {
            throw new InvalidOperationException("Die OIDC-Discovery muss HTTPS verwenden.");
        }

        return new OidcSettings(
            issuer,
            metadataAddress,
            Required(configuration, "Authentication:Oidc:ClientId"),
            Required(configuration, "Authentication:Oidc:ClientSecret"));
    }
}

internal sealed record SessionSettings(TimeSpan IdleTimeout, TimeSpan MaximumSessionDuration)
{
    public static SessionSettings Load(IConfiguration configuration)
    {
        var idleMinutes = ReadPositiveMinutes(configuration, "Authentication:Session:IdleMinutes", 15);
        var maximumMinutes = ReadPositiveMinutes(configuration, "Authentication:Session:MaximumMinutes", 480);
        if (maximumMinutes < idleMinutes)
        {
            throw new InvalidOperationException("Die maximale Sitzungsdauer muss mindestens so lang wie die Leerlaufzeit sein.");
        }

        return new SessionSettings(TimeSpan.FromMinutes(idleMinutes), TimeSpan.FromMinutes(maximumMinutes));
    }

    private static int ReadPositiveMinutes(IConfiguration configuration, string key, int defaultValue)
    {
        var raw = configuration[key];
        if (raw is null)
        {
            return defaultValue;
        }

        if (!int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var value) || value <= 0)
        {
            throw new InvalidOperationException($"Die Konfiguration {key} muss eine positive Minutenzahl sein.");
        }

        return value;
    }
}
