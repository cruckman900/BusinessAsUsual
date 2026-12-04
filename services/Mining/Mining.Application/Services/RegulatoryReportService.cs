using System.Text;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

/// <summary>
/// Generates simple CSV regulatory compliance exports. Uses a minimal hand-rolled
/// CSV writer (no external dependency) consistent with lightweight export needs.
/// </summary>
public class RegulatoryReportService : IRegulatoryReportService
{
    private readonly IEnvironmentalReadingRepository _environmentalReadingRepository;
    private readonly IPermitRepository _permitRepository;
    private readonly ISafetyIncidentRepository _safetyIncidentRepository;

    public RegulatoryReportService(
        IEnvironmentalReadingRepository environmentalReadingRepository,
        IPermitRepository permitRepository,
        ISafetyIncidentRepository safetyIncidentRepository)
    {
        _environmentalReadingRepository = environmentalReadingRepository;
        _permitRepository = permitRepository;
        _safetyIncidentRepository = safetyIncidentRepository;
    }

    public async Task<byte[]> ExportEnvironmentalReadingsCsvAsync()
    {
        var readings = await _environmentalReadingRepository.GetAllAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Site,ReadingType,Value,Unit,Threshold,Exceedance,RecordedAtUtc,RecordedBy,Notes");

        foreach (var r in readings)
        {
            sb.AppendLine(string.Join(',',
                Csv(r.ExtractionSite?.Name),
                Csv(r.ReadingType.ToString()),
                Csv(r.Value.ToString()),
                Csv(r.Unit),
                Csv(r.ThresholdValue?.ToString() ?? string.Empty),
                Csv(r.IsExceedance ? "Yes" : "No"),
                Csv(r.RecordedAtUtc.ToString("u")),
                Csv(r.RecordedBy),
                Csv(r.Notes)));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<byte[]> ExportPermitsCsvAsync()
    {
        var permits = await _permitRepository.GetAllAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Site,Name,PermitNumber,PermitType,IssuingAuthority,IssuedDate,ExpirationDate,Status,Notes");

        foreach (var p in permits)
        {
            sb.AppendLine(string.Join(',',
                Csv(p.ExtractionSite?.Name),
                Csv(p.Name),
                Csv(p.PermitNumber),
                Csv(p.PermitType.ToString()),
                Csv(p.IssuingAuthority),
                Csv(p.IssuedDate.ToString("yyyy-MM-dd")),
                Csv(p.ExpirationDate.ToString("yyyy-MM-dd")),
                Csv(p.Status.ToString()),
                Csv(p.Notes)));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<byte[]> ExportSafetyIncidentsCsvAsync()
    {
        var incidents = await _safetyIncidentRepository.GetAllAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Site,Title,Severity,Status,RegulatoryClassification,IsLostTimeInjury,LostTimeDays,RegulatoryReportNumber,ReportedAtUtc,ResolvedAtUtc");

        foreach (var i in incidents)
        {
            sb.AppendLine(string.Join(',',
                Csv(i.ExtractionSite?.Name),
                Csv(i.Title),
                Csv(i.Severity.ToString()),
                Csv(i.Status.ToString()),
                Csv(i.RegulatoryClassification.ToString()),
                Csv(i.IsLostTimeInjury ? "Yes" : "No"),
                Csv(i.LostTimeDays?.ToString() ?? string.Empty),
                Csv(i.RegulatoryReportNumber),
                Csv(i.ReportedAtUtc.ToString("u")),
                Csv(i.ResolvedAtUtc?.ToString("u") ?? string.Empty)));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string Csv(string? value)
    {
        value ??= string.Empty;
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        return value;
    }
}
