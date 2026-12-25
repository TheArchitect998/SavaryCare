using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

public class HealthTests
{
    private static WebApplicationFactory<Program> CreateApp() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:Host"] = "127.0.0.1",
                    ["Database:Name"] = "unused",
                    ["Database:User"] = "unused",
                    ["Database:Password"] = "unused",
                    ["Authentication:Oidc:Issuer"] = "http://localhost:1411",
                    ["Authentication:Oidc:MetadataAddress"] = "http://pocket-id:1411/.well-known/openid-configuration",
                    ["Authentication:Oidc:ClientId"] = "test-client",
                    ["Authentication:Oidc:ClientSecret"] = "test-client-secret"
                })));

    [Fact]
    public async Task Live_reports_success_without_database()
    {
        await using var app = CreateApp();
        using var client = app.CreateClient();
        var response = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Ready_reports_failure_without_database_and_no_details()
    {
        await using var app = CreateApp();
        using var client = app.CreateClient();
        var response = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Unknown_route_is_not_exposed()
    {
        await using var app = CreateApp();
        using var client = app.CreateClient();
        var response = await client.GetAsync("/patients");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Missing_database_configuration_prevents_start()
    {
        await using var app = CreateApp().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:Password"] = ""
                })));
        var exception = Assert.Throws<InvalidOperationException>(() => app.CreateClient());
        Assert.Contains("Database:Password", exception.Message);
    }
}
