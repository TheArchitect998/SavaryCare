using System.Collections.Concurrent;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.WebUtilities;
using Npgsql;
using Savary.Verwaltung.Authentication;
using Xunit;

public class AuthenticationTests
{
    private const string Issuer = "http://localhost:1411";
    private const string ClientId = "verwaltung-test-client";
    private const string OidcScheme = "Savary.Verwaltung.Oidc";

    [Fact]
    public async Task Login_uses_authorization_code_pkce_and_requires_fresh_authentication()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var challenge = await StartLoginAsync(client, fixture.Provider);
        var query = QueryHelpers.ParseQuery(challenge.Query);

        Assert.Equal("code", query["response_type"]);
        Assert.Equal("S256", query["code_challenge_method"]);
        Assert.False(string.IsNullOrWhiteSpace(query["code_challenge"]));
        Assert.Equal("login", query["prompt"]);
        Assert.Equal("0", query["max_age"]);
        Assert.Equal("http://localhost/auth/signin-oidc", query["redirect_uri"]);

        var callbackResponse = await CompleteLoginAsync(client, fixture.Provider, query["state"].ToString());
        Assert.Equal(HttpStatusCode.Redirect, callbackResponse.StatusCode);
        var sessionCookie = callbackResponse.Headers.GetValues("Set-Cookie")
            .Single(cookie => cookie.StartsWith("Savary.Verwaltung.Session=", StringComparison.Ordinal));
        Assert.Contains("httponly", sessionCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("synthetic-user", sessionCookie, StringComparison.Ordinal);
        Assert.DoesNotContain("synthetic-access-token", sessionCookie, StringComparison.Ordinal);
        Assert.True(fixture.Provider.TokenRequestHadCodeVerifier);
        var sessionResponse = await client.GetAsync("/auth/session");
        Assert.Equal(HttpStatusCode.OK, sessionResponse.StatusCode);
        Assert.True(sessionResponse.Headers.CacheControl!.NoStore);
    }

    [Fact]
    public async Task Login_redirects_to_a_fixed_error_code_when_discovery_has_a_different_issuer()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        fixture.Provider.DiscoveryIssuer = "http://unexpected-issuer";

        var response = await client.GetAsync("/auth/login");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/?authError=provider-unavailable", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Login_redirects_to_a_fixed_error_code_when_provider_is_unavailable()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        fixture.Provider.DiscoveryUnavailable = true;

        var response = await client.GetAsync("/auth/login");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/?authError=provider-unavailable", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Login_redirects_to_a_fixed_error_code_when_provider_times_out()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        fixture.Provider.DiscoveryTimesOut = true;

        var response = await client.GetAsync("/auth/login");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/?authError=provider-unavailable", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Login_rejects_an_invalid_state()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var challenge = await StartLoginAsync(client, fixture.Provider);
        var state = QueryHelpers.ParseQuery(challenge.Query)["state"].ToString();

        var response = await client.GetAsync($"/auth/signin-oidc?code=test-code&state={Uri.EscapeDataString(state + "invalid")}");

        AssertCallbackErrorRedirect(response);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/session")).StatusCode);
    }

    [Fact]
    public async Task Login_rejects_a_nonce_that_does_not_match_the_challenge()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var challenge = await StartLoginAsync(client, fixture.Provider);
        var query = QueryHelpers.ParseQuery(challenge.Query);
        fixture.Provider.NonceOverride = "different-nonce";

        var response = await CallbackAsync(client, query["state"].ToString());

        AssertCallbackErrorRedirect(response);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/session")).StatusCode);
    }

    [Fact]
    public async Task Login_rejects_an_id_token_from_the_wrong_issuer()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var challenge = await StartLoginAsync(client, fixture.Provider);
        var state = QueryHelpers.ParseQuery(challenge.Query)["state"].ToString();
        fixture.Provider.TokenIssuer = "http://unexpected-issuer";

        var response = await CallbackAsync(client, state);

        AssertCallbackErrorRedirect(response);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/session")).StatusCode);
    }

    [Fact]
    public async Task Login_rejects_a_provider_session_older_than_the_login_request()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var challenge = await StartLoginAsync(client, fixture.Provider);
        var state = QueryHelpers.ParseQuery(challenge.Query)["state"].ToString();
        fixture.Provider.AuthenticationTimeOffset = TimeSpan.FromMinutes(-10);

        var response = await CallbackAsync(client, state);

        AssertCallbackErrorRedirect(response);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/session")).StatusCode);
    }

    [Fact]
    public async Task Login_cancellation_does_not_create_a_session()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var challenge = await StartLoginAsync(client, fixture.Provider);
        var state = QueryHelpers.ParseQuery(challenge.Query)["state"].ToString();

        var response = await client.GetAsync(
            $"/auth/signin-oidc?error=access_denied&error_description=private-provider-message&state={Uri.EscapeDataString(state)}");

        AssertCallbackErrorRedirect(response);
        Assert.DoesNotContain("private-provider-message", response.Headers.Location!.ToString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/session")).StatusCode);
    }

    [Fact]
    public async Task Expired_server_session_is_rejected()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var challenge = await StartLoginAsync(client, fixture.Provider);
        var state = QueryHelpers.ParseQuery(challenge.Query)["state"].ToString();
        await CompleteLoginAsync(client, fixture.Provider, state);

        fixture.TicketStore.ExpireAll();
        var response = await client.GetAsync("/auth/session");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Callback_ticket_store_failure_redirects_without_authenticating_and_logs_no_database_details()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var challenge = await StartLoginAsync(client, fixture.Provider);
        var state = QueryHelpers.ParseQuery(challenge.Query)["state"].ToString();
        fixture.TicketStore.FailStore = true;

        var response = await CallbackAsync(client, state);

        AssertCallbackErrorRedirect(response);
        Assert.Contains(
            response.Headers.GetValues("Set-Cookie"),
            cookie => cookie.StartsWith("Savary.Verwaltung.Session=;", StringComparison.Ordinal));
        fixture.TicketStore.FailStore = false;
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/session")).StatusCode);
        AssertDatabaseFailureLoggedWithoutDetails(fixture, "callback");
    }

    [Fact]
    public async Task Session_endpoint_returns_unavailable_when_ticket_store_is_down()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var challenge = await StartLoginAsync(client, fixture.Provider);
        var state = QueryHelpers.ParseQuery(challenge.Query)["state"].ToString();
        await CompleteLoginAsync(client, fixture.Provider, state);
        fixture.TicketStore.FailRetrieve = true;

        var response = await client.GetAsync("/auth/session");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        Assert.Null(response.Headers.Location);
        AssertDatabaseFailureLoggedWithoutDetails(fixture, "session");
    }

    [Fact]
    public async Task Logout_clears_the_browser_cookie_and_does_not_redirect_to_provider_if_ticket_removal_fails()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var challenge = await StartLoginAsync(client, fixture.Provider);
        var state = QueryHelpers.ParseQuery(challenge.Query)["state"].ToString();
        await CompleteLoginAsync(client, fixture.Provider, state);
        var tokenResponse = await client.GetAsync("/auth/antiforgery-token");
        var token = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync())
            .RootElement.GetProperty("requestToken").GetString();
        fixture.TicketStore.FailRemove = true;

        using var logoutRequest = new HttpRequestMessage(HttpMethod.Post, "/auth/logout")
        {
            Content = new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token!)
            ])
        };
        var response = await client.SendAsync(logoutRequest);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/?authError=session-unavailable", response.Headers.Location!.ToString());
        Assert.Contains(
            response.Headers.GetValues("Set-Cookie"),
            cookie => cookie.StartsWith("Savary.Verwaltung.Session=;", StringComparison.Ordinal));
        fixture.TicketStore.FailRemove = false;
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/session")).StatusCode);
        AssertDatabaseFailureLoggedWithoutDetails(fixture, "logout");
    }

    [Fact]
    public async Task Session_checks_do_not_extend_the_idle_timeout()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var challenge = await StartLoginAsync(client, fixture.Provider);
        var state = QueryHelpers.ParseQuery(challenge.Query)["state"].ToString();
        await CompleteLoginAsync(client, fixture.Provider, state);
        var originalExpiry = fixture.TicketStore.LatestExpiry;

        fixture.TimeProvider.Advance(TimeSpan.FromMinutes(8));
        var sessionResponse = await client.GetAsync("/auth/session");

        Assert.Equal(HttpStatusCode.OK, sessionResponse.StatusCode);
        Assert.Equal(originalExpiry, fixture.TicketStore.LatestExpiry);
        Assert.False(sessionResponse.Headers.Contains("Set-Cookie"));

        fixture.TimeProvider.Advance(TimeSpan.FromMinutes(8));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/session")).StatusCode);
    }

    [Fact]
    public async Task Logout_form_token_clears_local_session_and_redirects_to_the_provider()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var challenge = await StartLoginAsync(client, fixture.Provider);
        var state = QueryHelpers.ParseQuery(challenge.Query)["state"].ToString();
        await CompleteLoginAsync(client, fixture.Provider, state);

        var tokenResponse = await client.GetAsync("/auth/antiforgery-token");
        var token = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync())
            .RootElement.GetProperty("requestToken").GetString();
        Assert.NotNull(token);
        using var logoutRequest = new HttpRequestMessage(HttpMethod.Post, "/auth/logout")
        {
            Content = new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token!)
            ])
        };
        var logoutResponse = await client.SendAsync(logoutRequest);

        Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);
        Assert.Equal("http://localhost:1411/api/oidc/end-session", logoutResponse.Headers.Location!.GetLeftPart(UriPartial.Path));
        var logoutQuery = QueryHelpers.ParseQuery(logoutResponse.Headers.Location.Query);
        Assert.Equal("http://localhost/auth/signout-callback-oidc", logoutQuery["post_logout_redirect_uri"]);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/session")).StatusCode);
    }

    [Fact]
    public async Task Authentication_responses_are_not_cacheable()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var loginResponse = await client.GetAsync("/auth/login");
        var tokenResponse = await client.GetAsync("/auth/antiforgery-token");

        Assert.True(loginResponse.Headers.CacheControl!.NoStore);
        Assert.True(tokenResponse.Headers.CacheControl!.NoStore);
    }

    [Fact]
    public async Task Logout_without_antiforgery_token_does_not_sign_out_or_redirect()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var challenge = await StartLoginAsync(client, fixture.Provider);
        var state = QueryHelpers.ParseQuery(challenge.Query)["state"].ToString();
        await CompleteLoginAsync(client, fixture.Provider, state);

        var response = await client.PostAsync("/auth/logout", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/auth/session")).StatusCode);
    }

    [Fact]
    public void Sliding_renewal_cannot_extend_the_absolute_session_expiry()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        var absoluteExpiry = now.AddHours(8);
        var properties = new AuthenticationProperties
        {
            ExpiresUtc = absoluteExpiry.AddMinutes(15)
        };
        properties.Items[AuthenticationConstants.AbsoluteExpiresAt] =
            absoluteExpiry.ToUnixTimeMilliseconds().ToString();
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(), properties, "test");

        Assert.Equal(absoluteExpiry, SessionTicketExpiry.Limit(ticket, now));
        Assert.Equal(absoluteExpiry, ticket.Properties.ExpiresUtc);
    }

    private static async Task<Uri> StartLoginAsync(HttpClient client, TestOidcProvider provider)
    {
        var response = await client.GetAsync("/auth/login");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        provider.ExpectedNonce = QueryHelpers.ParseQuery(response.Headers.Location!.Query)["nonce"].ToString();
        return response.Headers.Location;
    }

    private static async Task<HttpResponseMessage> CompleteLoginAsync(HttpClient client, TestOidcProvider provider, string state)
    {
        provider.NonceOverride = null;
        provider.TokenIssuer = Issuer;
        provider.AuthenticationTimeOffset = TimeSpan.Zero;
        return await CallbackAsync(client, state);
    }

    private static Task<HttpResponseMessage> CallbackAsync(HttpClient client, string state) =>
        client.GetAsync($"/auth/signin-oidc?code=test-code&state={Uri.EscapeDataString(state)}");

    private static void AssertCallbackErrorRedirect(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/?authError=callback", response.Headers.Location!.ToString());
    }

    private static void AssertDatabaseFailureLoggedWithoutDetails(TestFixture fixture, string operation)
    {
        var entries = string.Join(Environment.NewLine, fixture.LoggerProvider.Messages);
        Assert.Contains(operation, entries, StringComparison.Ordinal);
        Assert.Contains(nameof(NpgsqlException), entries, StringComparison.Ordinal);
        Assert.DoesNotContain("synthetic-secret database detail", entries, StringComparison.Ordinal);
    }

    private static TestFixture CreateFixture()
    {
        var timeProvider = new MutableTimeProvider(DateTimeOffset.UtcNow);
        var provider = new TestOidcProvider(timeProvider);
        var ticketStore = new MemoryTicketStore(timeProvider);
        var loggerProvider = new CapturingLoggerProvider();
        var keyRingPath = Path.Combine(Path.GetTempPath(), "Savary.Tests", Guid.NewGuid().ToString("N"));
        var app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:Host"] = "127.0.0.1",
                    ["Database:Name"] = "unused",
                    ["Database:User"] = "unused",
                    ["Database:Password"] = "unused",
                    ["Authentication:Oidc:Issuer"] = Issuer,
                    ["Authentication:Oidc:MetadataAddress"] = "http://pocket-id:1411/.well-known/openid-configuration",
                    ["Authentication:Oidc:ClientId"] = ClientId,
                    ["Authentication:Oidc:ClientSecret"] = "test-client-secret",
                    ["DataProtection:KeyRingPath"] = keyRingPath
                }));
            builder.ConfigureTestServices(services =>
            {
                services.AddLogging(logging => logging.AddProvider(loggerProvider));
                services.AddSingleton<TimeProvider>(timeProvider);
                services.AddSingleton<ITicketStore>(ticketStore);
                services.PostConfigure<OpenIdConnectOptions>(OidcScheme, options =>
                {
                    options.ConfigurationManager = new TestConfigurationManager(provider);
                    options.Backchannel = new HttpClient(provider);
                    options.TokenValidationParameters.ValidIssuer = Issuer;
                    options.TokenValidationParameters.ValidAudience = ClientId;
                });
            });
        });

        return new TestFixture(app, provider, ticketStore, timeProvider, loggerProvider, keyRingPath);
    }

    private sealed record TestFixture(
        WebApplicationFactory<Program> App,
        TestOidcProvider Provider,
        MemoryTicketStore TicketStore,
        MutableTimeProvider TimeProvider,
        CapturingLoggerProvider LoggerProvider,
        string KeyRingPath) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await App.DisposeAsync();
            if (Directory.Exists(KeyRingPath))
            {
                Directory.Delete(KeyRingPath, recursive: true);
            }
        }
    }

    private sealed class MutableTimeProvider(DateTimeOffset initial) : TimeProvider
    {
        private DateTimeOffset now = initial;

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan by) => now = now.Add(by);
    }

    private sealed class MemoryTicketStore(TimeProvider timeProvider) : ITicketStore
    {
        private readonly ConcurrentDictionary<string, (byte[] Ticket, DateTimeOffset ExpiresAt)> tickets = new();
        public DateTimeOffset? LatestExpiry { get; private set; }
        public bool FailStore { get; set; }
        public bool FailRetrieve { get; set; }
        public bool FailRemove { get; set; }

        public Task<string> StoreAsync(AuthenticationTicket ticket)
        {
            if (FailStore)
            {
                return Task.FromException<string>(DatabaseFailure());
            }

            var expiresAt = SessionTicketExpiry.Limit(ticket, timeProvider.GetUtcNow());
            LatestExpiry = expiresAt;
            var key = Guid.NewGuid().ToString("N");
            tickets[key] = (TicketSerializer.Default.Serialize(ticket), expiresAt);
            return Task.FromResult(key);
        }

        public Task RenewAsync(string key, AuthenticationTicket ticket)
        {
            var expiresAt = SessionTicketExpiry.Limit(ticket, timeProvider.GetUtcNow());
            LatestExpiry = expiresAt;
            if (tickets.ContainsKey(key))
            {
                tickets[key] = (TicketSerializer.Default.Serialize(ticket), expiresAt);
            }

            return Task.CompletedTask;
        }

        public Task<AuthenticationTicket?> RetrieveAsync(string key)
        {
            if (FailRetrieve)
            {
                return Task.FromException<AuthenticationTicket?>(DatabaseFailure());
            }

            if (!tickets.TryGetValue(key, out var stored))
            {
                return Task.FromResult<AuthenticationTicket?>(null);
            }

            if (stored.ExpiresAt <= timeProvider.GetUtcNow())
            {
                tickets.TryRemove(key, out _);
                return Task.FromResult<AuthenticationTicket?>(null);
            }

            return Task.FromResult(TicketSerializer.Default.Deserialize(stored.Ticket));
        }

        public Task RemoveAsync(string key)
        {
            if (FailRemove)
            {
                return Task.FromException(DatabaseFailure());
            }

            tickets.TryRemove(key, out _);
            return Task.CompletedTask;
        }

        private static NpgsqlException DatabaseFailure() =>
            new("synthetic-secret database detail");

        public void ExpireAll()
        {
            foreach (var key in tickets.Keys)
            {
                tickets.TryRemove(key, out _);
            }
        }
    }

    private sealed class TestOidcProvider(TimeProvider timeProvider) : HttpMessageHandler
    {
        public string? ExpectedNonce { get; set; }
        public string? NonceOverride { get; set; }
        public string TokenIssuer { get; set; } = Issuer;
        public string DiscoveryIssuer { get; set; } = Issuer;
        public bool DiscoveryUnavailable { get; set; }
        public bool DiscoveryTimesOut { get; set; }
        public TimeSpan AuthenticationTimeOffset { get; set; }
        public bool TokenRequestHadCodeVerifier { get; private set; }
        public RsaSecurityKey RsaKey { get; } = new(RSA.Create(2048));

        public OpenIdConnectConfiguration Configuration
        {
            get
            {
                var configuration = new OpenIdConnectConfiguration
                {
                    Issuer = DiscoveryIssuer,
                    AuthorizationEndpoint = "http://localhost:1411/authorize",
                    TokenEndpoint = "http://pocket-id:1411/api/oidc/token",
                    EndSessionEndpoint = "http://localhost:1411/api/oidc/end-session"
                };
                configuration.SigningKeys.Add(RsaKey);
                return configuration;
            }
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var form = await request.Content!.ReadAsStringAsync(cancellationToken);
            var parameters = QueryHelpers.ParseQuery(form);
            TokenRequestHadCodeVerifier = parameters.ContainsKey("code_verifier");

            var authTime = timeProvider.GetUtcNow().Add(AuthenticationTimeOffset).ToUnixTimeSeconds();
            var claims = new Dictionary<string, object>
            {
                ["sub"] = "synthetic-user",
                ["nonce"] = NonceOverride ?? ExpectedNonce ?? "",
                ["auth_time"] = authTime
            };
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = TokenIssuer,
                Audience = ClientId,
                IssuedAt = timeProvider.GetUtcNow().UtcDateTime,
                NotBefore = timeProvider.GetUtcNow().AddMinutes(-1).UtcDateTime,
                Expires = timeProvider.GetUtcNow().AddMinutes(5).UtcDateTime,
                Claims = claims,
                SigningCredentials = new SigningCredentials(RsaKey, SecurityAlgorithms.RsaSha256)
            };
            var idToken = new JsonWebTokenHandler().CreateToken(descriptor);
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    token_type = "Bearer",
                    access_token = "synthetic-access-token",
                    id_token = idToken,
                    expires_in = 300
                }), Encoding.UTF8, "application/json")
            };
            return response;
        }
    }

    private sealed class TestConfigurationManager(TestOidcProvider provider)
        : IConfigurationManager<OpenIdConnectConfiguration>
    {
        public Task<OpenIdConnectConfiguration> GetConfigurationAsync(CancellationToken cancel)
        {
            if (provider.DiscoveryUnavailable)
            {
                return Task.FromException<OpenIdConnectConfiguration>(
                    new HttpRequestException("private-provider-message"));
            }
            if (provider.DiscoveryTimesOut)
            {
                return Task.FromException<OpenIdConnectConfiguration>(
                    new TaskCanceledException("private-provider-timeout"));
            }

            return Task.FromResult(provider.Configuration);
        }

        public void RequestRefresh()
        {
        }
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentQueue<string> messages = new();

        public IReadOnlyCollection<string> Messages => messages.ToArray();

        public ILogger CreateLogger(string categoryName) => new CapturingLogger(messages);

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(ConcurrentQueue<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                messages.Enqueue(formatter(state, null));
            }
        }
    }
}
