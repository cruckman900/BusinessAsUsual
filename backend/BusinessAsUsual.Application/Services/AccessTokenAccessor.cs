using System.Threading;

namespace BusinessAsUsual.Application.Services
{
    /// <summary>
    /// Provides ambient access to the current Blazor circuit/request's Platform-issued JWT
    /// across DI scope boundaries that scoped services cannot cross - most notably
    /// <see cref="IHttpClientFactory"/> message handlers, whose <c>DelegatingHandler</c>
    /// instances are constructed and cached from an internal factory-managed scope rather than
    /// the scope of the code that calls <c>CreateClient</c>/<c>CreateClient&lt;T&gt;</c>.
    /// </summary>
    /// <remarks>
    /// Mirrors <see cref="ITenantContextAccessor"/>'s design exactly, for the same reason:
    /// this must be registered as a <b>Singleton</b> and backed by an <see cref="AsyncLocal{T}"/>
    /// so the value flows correctly along the logical async call chain (including a Blazor
    /// Server circuit's per-circuit <c>ExecutionContext</c>). See
    /// <c>docs/JWT_AUTHENTICATION.md</c> for the full token-bridge architecture this supports.
    /// </remarks>
    public interface IAccessTokenAccessor
    {
        /// <summary>
        /// Gets or sets the raw JWT (no "Bearer " prefix) flowing through the current logical
        /// async call chain. Null when the user is unauthenticated or no token was preserved.
        /// </summary>
        string? Current { get; set; }
    }

    /// <inheritdoc cref="IAccessTokenAccessor"/>
    public sealed class AccessTokenAccessor : IAccessTokenAccessor
    {
        private static readonly AsyncLocal<string?> _current = new();

        /// <inheritdoc/>
        public string? Current
        {
            get => _current.Value;
            set => _current.Value = value;
        }
    }
}
