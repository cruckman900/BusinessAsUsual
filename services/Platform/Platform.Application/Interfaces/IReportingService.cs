using Platform.Application.DTOs;

namespace Platform.Application.Interfaces;

/// <summary>
/// Provides the catalog of platform reports and tracks when each was last generated for the
/// current tenant.
/// </summary>
public interface IReportingService
{
    Task<IEnumerable<ReportDto>> GetReportsAsync();

    /// <summary>
    /// Marks the given report as generated "now" for the current tenant and returns the updated DTO.
    /// </summary>
    Task<ReportDto> GenerateReportAsync(string key);
}
