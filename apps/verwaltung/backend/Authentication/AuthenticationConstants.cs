namespace Savary.Verwaltung.Authentication;

internal static class AuthenticationConstants
{
    public const string CookieScheme = "Savary.Verwaltung.Cookie";
    public const string OpenIdConnectScheme = "Savary.Verwaltung.Oidc";
    public const string CookieName = "Savary.Verwaltung.Session";
    public const string AbsoluteExpiresAt = "savary:session-absolute-expires-at";
    public const string LoginStartedAt = "savary:oidc-login-started-at";
    public const string AntiforgeryHeaderName = "X-Savary-Antiforgery";
    public const string CallbackErrorRedirectUri = "/?authError=callback";
    public const string ProviderUnavailableRedirectUri = "/?authError=provider-unavailable";
    public const string SessionStoreUnavailableRedirectUri = "/?authError=session-unavailable";
    public const string CallbackPath = "/auth/signin-oidc";
    public const string SignedOutCallbackPath = "/auth/signout-callback-oidc";
}
