using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;

namespace Savary.Verwaltung.Authentication;

public static class VerwaltungAuthenticationEndpoints
{
    public static IEndpointRouteBuilder MapVerwaltungAuthenticationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var authentication = endpoints.MapGroup("/auth");

        authentication.MapGet("/login", () =>
            Results.Challenge(
                new AuthenticationProperties { RedirectUri = "/" },
                [AuthenticationConstants.OpenIdConnectScheme]));

        authentication.MapGet("/antiforgery-token", (HttpContext context, IAntiforgery antiforgery) =>
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Ok(new { requestToken = tokens.RequestToken });
        });

        authentication.MapGet("/session", () => Results.Ok(new { authenticated = true }))
            .RequireAuthorization();

        authentication.MapPost("/logout", async (
            HttpContext context,
            IAntiforgery antiforgery) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context))
            {
                return Results.BadRequest();
            }

            await context.SignOutAsync(AuthenticationConstants.CookieScheme);
            await context.SignOutAsync(
                AuthenticationConstants.OpenIdConnectScheme,
                new AuthenticationProperties { RedirectUri = "/" });
            return Results.Empty;
        });

        return endpoints;
    }
}
