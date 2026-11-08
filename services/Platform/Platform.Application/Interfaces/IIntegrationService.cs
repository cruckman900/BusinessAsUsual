using Platform.Application.DTOs;

namespace Platform.Application.Interfaces;

/// <summary>
/// Manages third-party integration connections for the current tenant.
/// </summary>
public interface IIntegrationService
{
    Task<IEnumerable<IntegrationDto>> GetIntegrationsAsync();

    /// <summary>Enables or disables the given integration for the current tenant.</summary>
    Task<IntegrationDto> SetEnabledAsync(string key, bool isEnabled);
}
