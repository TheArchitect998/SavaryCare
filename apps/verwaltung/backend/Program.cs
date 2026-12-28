using Savary.Health;
using Savary.Verwaltung.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDatabaseHealth();
builder.Services.AddVerwaltungAuthentication(builder.Configuration, builder.Environment);
var app = builder.Build();
app.Services.GetRequiredService<NpgsqlDataSource>();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/auth", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Headers.CacheControl = "no-store";
    }

    await next();
});
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (NpgsqlException exception)
    {
        var operation = context.Request.Path.Value switch
        {
            AuthenticationConstants.CallbackPath => "callback",
            "/auth/session" => "session",
            "/auth/logout" => "logout",
            _ => null
        };
        if (operation is null)
        {
            throw;
        }

        var logger = context.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Savary.Verwaltung.Authentication.SessionStore");
        logger.LogError(
            "Authentication {Operation} failed because session storage is unavailable ({ExceptionType}).",
            operation,
            exception.GetType().Name);

        if (operation is "callback" or "logout")
        {
            DeleteSessionCookie(context);
        }

        if (operation == "callback")
        {
            context.Response.Redirect(AuthenticationConstants.CallbackErrorRedirectUri);
        }
        else if (operation == "logout")
        {
            context.Response.Redirect(AuthenticationConstants.SessionStoreUnavailableRedirectUri);
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        }
    }
});
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthEndpoints();
app.MapVerwaltungAuthenticationEndpoints();
app.Run();

static void DeleteSessionCookie(HttpContext context)
{
    var cookieOptions = context.RequestServices
        .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
        .Get(AuthenticationConstants.CookieScheme);
    context.Response.Cookies.Delete(
        AuthenticationConstants.CookieName,
        cookieOptions.Cookie.Build(context));
}

public partial class Program;
