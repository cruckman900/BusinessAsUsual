using System.Text.RegularExpressions;
using BusinessAsUsual.Application.Services;
using CRM.Application.DTOs;
using CRM.Application.Interfaces;
using CRM.Domain.Entities;
using CRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CRM.Infrastructure.Services;

public class EfEmailTemplateService : IEmailTemplateService
{
    private static readonly Regex MergeFieldPattern = new(@"\{\{\s*(\w+)\s*\}\}", RegexOptions.Compiled);

    private readonly CrmDbContext _db;
    private readonly ITenantContext _tenant;

    public EfEmailTemplateService(CrmDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private IQueryable<EmailTemplate> Scoped => _db.EmailTemplates
        .Where(t => t.CompanyId == _tenant.CompanyId);

    public async Task<IEnumerable<EmailTemplateDto>> GetAllTemplatesAsync()
        => (await Scoped.ToListAsync()).Select(MapToDto);

    public async Task<IEnumerable<EmailTemplateDto>> GetTemplatesByCategoryAsync(string category)
        => (await Scoped.Where(t => t.Category == category).ToListAsync()).Select(MapToDto);

    public async Task<EmailTemplateDto?> GetTemplateByIdAsync(string id)
    {
        var template = await Scoped.FirstOrDefaultAsync(t => t.Id == id);
        return template is null ? null : MapToDto(template);
    }

    public async Task<IEnumerable<string>> GetCategoriesAsync()
        => await Scoped.Select(t => t.Category).Distinct().OrderBy(c => c).ToListAsync();

    public async Task<EmailTemplateDto> CreateTemplateAsync(CreateEmailTemplateRequest request)
    {
        var template = new EmailTemplate
        {
            CompanyId = _tenant.CompanyId,
            Name = request.Name,
            Category = request.Category,
            Subject = request.Subject,
            Body = request.Body,
            IsActive = request.IsActive,
            CreatedDate = DateTime.UtcNow
        };

        _db.EmailTemplates.Add(template);
        await _db.SaveChangesAsync();
        return MapToDto(template);
    }

    public async Task<EmailTemplateDto> UpdateTemplateAsync(string id, UpdateEmailTemplateRequest request)
    {
        var template = await Scoped.FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new KeyNotFoundException($"Email template {id} not found");

        template.Name = request.Name;
        template.Category = request.Category;
        template.Subject = request.Subject;
        template.Body = request.Body;
        template.IsActive = request.IsActive;
        template.LastModifiedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return MapToDto(template);
    }

    public async Task DeleteTemplateAsync(string id)
    {
        var template = await Scoped.FirstOrDefaultAsync(t => t.Id == id);
        if (template is not null)
        {
            _db.EmailTemplates.Remove(template);
            await _db.SaveChangesAsync();
        }
    }

    public string ApplyMergeFields(string text, IReadOnlyDictionary<string, string?> values)
    {
        if (string.IsNullOrEmpty(text)) return text;

        return MergeFieldPattern.Replace(text, match =>
        {
            var token = match.Groups[1].Value;
            return values.TryGetValue(token, out var value) && value is not null
                ? value
                : match.Value;
        });
    }

    private static EmailTemplateDto MapToDto(EmailTemplate template) => new()
    {
        Id = template.Id,
        Name = template.Name,
        Category = template.Category,
        Subject = template.Subject,
        Body = template.Body,
        IsActive = template.IsActive,
        CreatedDate = template.CreatedDate,
        LastModifiedDate = template.LastModifiedDate,
        MergeFields = ExtractMergeFields(template.Subject, template.Body)
    };

    private static List<string> ExtractMergeFields(params string[] sources)
    {
        var fields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var source in sources)
        {
            if (string.IsNullOrEmpty(source)) continue;
            foreach (Match match in MergeFieldPattern.Matches(source))
            {
                fields.Add(match.Groups[1].Value);
            }
        }
        return fields.OrderBy(f => f).ToList();
    }
}
