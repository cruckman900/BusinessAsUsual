namespace Mining.Application.Services;

/// <summary>
/// Generates exportable regulatory compliance reports (CSV) for Category 1 Mining
/// data: environmental readings, permits, and safety incidents. Follows the same
/// simple CSV-export pattern used by the HR module's export service.
/// </summary>
public interface IRegulatoryReportService
{
    Task<byte[]> ExportEnvironmentalReadingsCsvAsync();
    Task<byte[]> ExportPermitsCsvAsync();
    Task<byte[]> ExportSafetyIncidentsCsvAsync();
}
