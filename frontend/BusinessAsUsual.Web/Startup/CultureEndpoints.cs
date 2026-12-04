using Microsoft.AspNetCore.Localization;

namespace BusinessAsUsual.Web.Startup
{
    /// <summary>
    /// Maps the culture-switching endpoint used by
    /// <see cref="BusinessAsUsual.Web.Components.LanguageSelector"/>. Blazor Server cannot
    /// hot-swap <see cref="System.Globalization.CultureInfo.CurrentUICulture"/> for an
    /// already-running circuit, so changing language performs a real HTTP round-trip: this
    /// endpoint writes the standard ASP.NET Core culture cookie (read by
    /// <c>UseRequestLocalization</c> on the next request) and redirects back to the page the
    /// user was on, which triggers a full page reload and a brand-new circuit that starts with
    /// the newly selected culture already applied.
    /// </summary>
    internal static class CultureEndpoints
    {
        public static void Map(WebApplication app)
        {
            app.MapGet("/culture/set", (
                string culture,
                string? returnUrl,
                HttpContext httpContext) => SetCultureAndRedirect(httpContext, culture, returnUrl));

            app.MapPost("/culture/set", (
                [Microsoft.AspNetCore.Mvc.FromForm] string culture,
                [Microsoft.AspNetCore.Mvc.FromForm] string? returnUrl,
                HttpContext httpContext) => SetCultureAndRedirect(httpContext, culture, returnUrl))
                .DisableAntiforgery();
        }

        private static IResult SetCultureAndRedirect(HttpContext httpContext, string culture, string? returnUrl)
        {
            var safeCulture = Program.SupportedCultures.Contains(culture, StringComparer.OrdinalIgnoreCase)
                ? culture
                : "en-US";

            httpContext.Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(safeCulture)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax
                });

            var redirectTarget = !string.IsNullOrEmpty(returnUrl) && returnUrl.StartsWith('/')
                ? returnUrl
                : "/";

            return Results.Redirect(redirectTarget);
        }
    }
}
