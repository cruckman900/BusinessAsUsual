namespace BusinessAsUsual.Shared.Auth;

/// <summary>
/// Shared constants for the cross-app cookie authentication scheme. Keeping these in one place
/// ensures every host (shell + service apps) agrees on the exact cookie name and claim types,
/// which is required for a cookie issued by one process to be understood by another.
/// </summary>
public static class SharedAuthDefaults
{
    /// <summary>
    /// Name of the shared authentication cookie. Deliberately short/stable - renaming this after
    /// going live would invalidate every signed-in session across every host simultaneously.
    /// </summary>
    public const string CookieName = ".BAU.Auth";

    /// <summary>
    /// Data Protection application name used to tag keys in the shared key ring. All hosts must
    /// use this exact value so they derive compatible protectors for the auth cookie.
    /// </summary>
    public const string DataProtectionApplicationName = "BusinessAsUsual";

    /// <summary>Claim carrying the signed-in user's active company/tenant id.</summary>
    public const string CompanyIdClaimType = "company_id";

    /// <summary>Claim carrying the signed-in user's active company/tenant display name.</summary>
    public const string CompanyNameClaimType = "company_name";

    /// <summary>Claim carrying the signed-in user's active tenant database name.</summary>
    public const string TenantDbClaimType = "tenant_db";

    /// <summary>
    /// Claim carrying the signed-in user's linked HR employee id (<c>Platform.Domain.Entities.User.EmployeeId</c>),
    /// when one exists. Service apps (e.g. LMS.Web) use this to resolve "who is the current
    /// learner" for progress tracking, quiz attempts, course assignments, etc.
    /// </summary>
    public const string EmployeeIdClaimType = "employee_id";

    /// <summary>
    /// Claim carrying the raw Platform-issued JWT (the same token <c>AuthService.LoginAsync</c>
    /// returns in <c>LoginResponseDto.Token</c>), stashed inside the shared auth cookie's
    /// encrypted payload at sign-in. This is NOT a standard identity claim - it exists purely so
    /// that <c>BearerTokenPropagationHandler</c> can retrieve the original JWT and forward it as
    /// an <c>Authorization: Bearer</c> header on outgoing calls to JWT-protected service APIs
    /// (HR.API, Finance.API, etc.), which require real bearer authentication and do not accept
    /// the shell's cookie. See <c>docs/JWT_AUTHENTICATION.md</c> for the full architecture.
    /// The cookie is encrypted via Data Protection, so this is no less secure than any other
    /// cookie claim - but it must never be logged or surfaced to the client in plaintext.
    /// </summary>
    public const string AccessTokenClaimType = "access_token";
}
