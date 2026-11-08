namespace BusinessAsUsual.Application.Services
{
    /// <summary>
    /// Scoped service that holds tenant context information for the current request.
    /// Populated by TenantResolutionMiddleware and consumed by repositories and services.
    /// </summary>
    public class TenantContext : ITenantContext
    {
        private readonly ITenantContextAccessor? _accessor;
        private Guid _companyId;
        private string _tenantDbName = string.Empty;
        private Guid? _userId;
        private bool _isResolved;

        /// <summary>
        /// Creates a new scoped tenant context. <paramref name="accessor"/> is optional so this
        /// type remains usable in hosts (or tests) that have not registered the singleton
        /// <see cref="ITenantContextAccessor"/>; when present, every <see cref="SetContext"/>
        /// call mirrors the resolved tenant into it so code running outside this scope (e.g.
        /// <see cref="IHttpClientFactory"/> message handlers) can still see the current tenant.
        /// </summary>
        /// <param name="accessor">
        /// Optional singleton <see cref="ITenantContextAccessor"/> to mirror resolved tenants into.
        /// </param>
        /// <param name="defaultTenant">
        /// Optional tenant to resolve immediately upon construction. Blazor Server hosts
        /// (e.g. the module shell) register this so that <c>@rendermode InteractiveServer</c>
        /// pages, which prerender once before any SignalR circuit exists (and therefore before
        /// <c>TenantContextCircuitHandler.OnCircuitOpenedAsync</c> runs), already have a
        /// resolved tenant available for outgoing <see cref="IHttpClientFactory"/> calls made
        /// during that prerender pass. Without this, the prerendered pass's API calls are sent
        /// with no tenant headers and are rejected with 401 by <c>TenantResolutionMiddleware</c>,
        /// only for the page to load correctly moments later once the circuit connects - the
        /// "flash of dashboard then error page" symptom. Leave null for API hosts, where an
        /// unresolved tenant must correctly cause the request to be rejected.
        /// </param>
        public TenantContext(ITenantContextAccessor? accessor = null, TenantSnapshot? defaultTenant = null)
        {
            _accessor = accessor;

            if (defaultTenant is not null)
            {
                SetContext(defaultTenant.CompanyId, defaultTenant.TenantDbName, defaultTenant.UserId);
            }
        }

        /// <inheritdoc/>
        public Guid CompanyId
        {
            get
            {
                if (!_isResolved)
                    throw new InvalidOperationException("Tenant context has not been resolved. Ensure TenantResolutionMiddleware is registered.");
                return _companyId;
            }
        }

        /// <inheritdoc/>
        public string TenantDbName
        {
            get
            {
                if (!_isResolved)
                    throw new InvalidOperationException("Tenant context has not been resolved. Ensure TenantResolutionMiddleware is registered.");
                return _tenantDbName;
            }
        }

        /// <inheritdoc/>
        public Guid? UserId => _userId;

        /// <inheritdoc/>
        public bool IsResolved => _isResolved;

        /// <inheritdoc/>
        public void SetContext(Guid companyId, string tenantDbName, Guid? userId = null)
        {
            // Intentionally allow re-resolution: Blazor Server circuits are long-lived and may
            // assign a default tenant at circuit-open (see TenantContextCircuitHandler) before
            // the user actually signs in and selects/confirms their real tenant (see
            // Login.razor), or a user may explicitly switch tenants mid-session. The most
            // recent call always wins.
            _companyId = companyId;
            _tenantDbName = tenantDbName ?? throw new ArgumentNullException(nameof(tenantDbName));
            _userId = userId;
            _isResolved = true;

            // Mirror into the ambient accessor (if registered) so code running outside this
            // scoped instance's DI scope - e.g. IHttpClientFactory message handlers such as
            // TenantPropagationHandler - can still read the current tenant safely. AsyncLocal
            // flows with the logical call chain, so this stays correct per Blazor circuit /
            // per HTTP request without needing to inject the Scoped ITenantContext itself.
            if (_accessor is not null)
            {
                _accessor.Current = new TenantSnapshot(_companyId, _tenantDbName, _userId);
            }
        }
    }
}
