using BusinessAsUsual.Application.Services;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Http;

namespace BusinessAsUsual.Web.Services
{
    /// <summary>
    /// Circuit handler that initializes tenant context at the start of each Blazor Server circuit.
    /// Reads the tenant (company_id/tenant_db claims) from the cookie-authenticated
    /// <see cref="HttpContext.User"/> captured at circuit start, falling back to the default
    /// demo tenant when unauthenticated (e.g. the pre-login circuit rendering /login).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Why this handler also overrides <see cref="CreateInboundActivityHandler"/>:</b> The
    /// scoped <see cref="ITenantContext"/> mirrors its resolved tenant into the singleton
    /// <see cref="ITenantContextAccessor"/>, which is backed by an <see cref="AsyncLocal{T}"/>
    /// so that <c>IHttpClientFactory</c> message handlers (see
    /// <c>TenantPropagationHandler</c>) can see it despite living in a different DI scope.
    /// However, <see cref="OnCircuitOpenedAsync"/> only runs once, on a single
    /// <see cref="ExecutionContext"/> branch, when the circuit is first created. Every
    /// subsequent dispatch on that circuit (a component's <c>OnInitializedAsync</c>, a button
    /// click, a timer-driven refresh, etc.) is invoked by the Blazor circuit's dispatcher from
    /// a *new* logical call chain coming off the SignalR transport - the AsyncLocal value set
    /// during circuit-open does not automatically flow into it. That is why the initial
    /// shell/dashboard renders fine (its HTTP calls happen to run during/near circuit-open) but
    /// later component-driven calls - e.g. Finance's Quick Stats or HR's live timesheet feed,
    /// both loaded from <c>OnInitializedAsync</c> after the circuit is fully up - see an empty
    /// accessor and get rejected with 401 by <c>TenantResolutionMiddleware</c>. Re-asserting the
    /// tenant into the accessor at the start of every inbound circuit activity guarantees it is
    /// present for any HTTP call the activity makes, regardless of which execution context
    /// dispatched it.
    /// </para>
    /// </remarks>
    public class TenantContextCircuitHandler : CircuitHandler
    {
        private readonly ITenantContext _tenantContext;
        private readonly ITenantContextAccessor _tenantContextAccessor;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<TenantContextCircuitHandler> _logger;

        public TenantContextCircuitHandler(
            ITenantContext tenantContext,
            ITenantContextAccessor tenantContextAccessor,
            IHttpContextAccessor httpContextAccessor,
            ILogger<TenantContextCircuitHandler> logger)
        {
            _tenantContext = tenantContext;
            _tenantContextAccessor = tenantContextAccessor;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        private (Guid CompanyId, string TenantDb) ResolveTenantFromCookie()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated == true)
            {
                var companyIdClaim = user.FindFirst("company_id")?.Value;
                var tenantDb = user.FindFirst("tenant_db")?.Value;

                if (Guid.TryParse(companyIdClaim, out var companyId) && !string.IsNullOrEmpty(tenantDb))
                {
                    return (companyId, tenantDb);
                }
            }

            return (AuthenticationService.DefaultCompanyId, AuthenticationService.DefaultTenantDbName);
        }

        public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            // Initialize tenant context for this circuit
            if (!_tenantContext.IsResolved)
            {
                var (companyId, tenantDb) = ResolveTenantFromCookie();
                _tenantContext.SetContext(companyId, tenantDb);
                _logger.LogInformation(
                    "Tenant context initialized for circuit {CircuitId}: CompanyId={CompanyId}, TenantDb={TenantDb}",
                    circuit.Id,
                    companyId,
                    tenantDb);
            }

            return base.OnCircuitOpenedAsync(circuit, cancellationToken);
        }

        public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            // Re-initialize if circuit reconnects
            if (!_tenantContext.IsResolved)
            {
                var (companyId, tenantDb) = ResolveTenantFromCookie();
                _tenantContext.SetContext(companyId, tenantDb);
                _logger.LogDebug(
                    "Tenant context re-initialized for circuit {CircuitId} on reconnection",
                    circuit.Id);
            }

            return base.OnConnectionUpAsync(circuit, cancellationToken);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// See the type-level remarks: this ensures the ambient <see cref="ITenantContextAccessor"/>
        /// snapshot is present for every render/event dispatch on this circuit, not just the
        /// initial circuit-open, so outgoing tenant-enforced HTTP calls made from
        /// <c>OnInitializedAsync</c>, event handlers, timers, etc. are never sent tenant-less.
        /// </remarks>
        public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(
            Func<CircuitInboundActivityContext, Task> next)
        {
            return async context =>
            {
                if (_tenantContext.IsResolved)
                {
                    _tenantContextAccessor.Current = new TenantSnapshot(
                        _tenantContext.CompanyId,
                        _tenantContext.TenantDbName,
                        _tenantContext.UserId);
                }

                await next(context);
            };
        }
    }
}
