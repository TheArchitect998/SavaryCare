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
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.WebUtilities;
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
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/auth/session")).StatusCode);
    }

    [Fact]
    public async Task Login_rejects_discovery_with_a_different_issuer()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        fixture.Provider.DiscoveryIssuer = "http://unexpected-issuer";

        var response = await client.GetAsync("/auth/login");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Login_rejects_an_invalid_state()
    {
        await using var fixture = CreateFixture();
        using var client = fixture.App.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var challenge = await StartLoginAsync(client, fixture.Provider);
        var state = QueryHelpers.ParseQuery(challenge.Query)["state"].ToString();

        var response = await client.GetAsync($"/auth/signin-oidc?code=test-code&state={Uri.EscapeDataString(state + "invalid")}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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
            $"/auth/signin-oidc?error=access_denied&state={Uri.EscapeDataString(state)}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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
    public async Task Logout_clears_local_session_and_redirects_to_the_provider()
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
        using var logoutRequest = new HttpRequestMessage(HttpMethod.Post, "/auth/logout");
        logoutRequest.Headers.Add("X-Savary-Antiforgery", token);
        var logoutResponse = await client.SendAsync(logoutRequest);

        Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);
        Assert.Equal("http://localhost:1411/api/oidc/end-session", logoutResponse.Headers.Location!.GetLeftPart(UriPartial.Path));
        var logoutQuery = QueryHelpers.ParseQuery(logoutResponse.Headers.Location.Query);
        Assert.Equal("http://localhost/auth/signout-callback-oidc", logoutQuery["post_logout_redirect_uri"]);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/session")).StatusCode);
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

    private static TestFixture CreateFixture()
    {
        var timeProvider = new MutableTimeProvider(DateTimeOffset.UtcNow);
        var provider = new TestOidcProvider(timeProvider);
        var ticketStore = new MemoryTicketStore(timeProvider);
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
                services.AddSingleton<TimeProvider>(timeProvider);
                services.AddSingleton<ITicketStore>(ticketStore);
                services.PostConfigure<OpenIdConnectOptions>(OidcScheme, options =>
                {
                    options.ConfigurationManager =
                        new StaticConfigurationManager<OpenIdConnectConfiguration>(provider.Configuration);
                    options.Backchannel = new HttpClient(provider);
                    options.TokenValidationParameters.ValidIssuer = Issuer;
                    options.TokenValidationParameters.ValidAudience = ClientId;
                });
            });
        });

        return new TestFixture(app, provider, ticketStore, keyRingPath);
    }

    private sealed record TestFixture(
        WebApplicationFactory<Program> App,
        TestOidcProvider Provider,
        MemoryTicketStore TicketStore,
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
    }

    private sealed class MemoryTicketStore(TimeProvider timeProvider) : ITicketStore
    {
        private readonly ConcurrentDictionary<string, (byte[] Ticket, DateTimeOffset ExpiresAt)> tickets = new();

        public Task<string> StoreAsync(AuthenticationTicket ticket)
        {
            var expiresAt = SessionTicketExpiry.Limit(ticket, timeProvider.GetUtcNow());
            var key = Guid.NewGuid().ToString("N");
            tickets[key] = (TicketSerializer.Default.Serialize(ticket), expiresAt);
            return Task.FromResult(key);
        }

        public Task RenewAsync(string key, AuthenticationTicket ticket)
        {
            var expiresAt = SessionTicketExpiry.Limit(ticket, timeProvider.GetUtcNow());
            if (tickets.ContainsKey(key))
            {
                tickets[key] = (TicketSerializer.Default.Serialize(ticket), expiresAt);
            }

            return Task.CompletedTask;
        }

        public Task<AuthenticationTicket?> RetrieveAsync(string key)
        {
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
            tickets.TryRemove(key, out _);
            return Task.CompletedTask;
        }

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
}
