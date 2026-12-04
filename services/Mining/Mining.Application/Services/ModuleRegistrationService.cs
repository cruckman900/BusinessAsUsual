using Microsoft.Extensions.Configuration;
using System.Net.Http.Json;

namespace Mining.Application.Services;

public interface IModuleRegistrationService
{
    Task RegisterWithModuleRegistryAsync();
}

/// <summary>
/// Registers the Mining module with the Module Registry so the shell can
/// discover it and build navigation/health status. Mirrors HR's
/// ModuleRegistrationService shape (same request contract, same retry owner:
/// ModuleRegistrationHostedService).
/// </summary>
public class ModuleRegistrationService : IModuleRegistrationService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public ModuleRegistrationService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task RegisterWithModuleRegistryAsync()
    {
        var registryUrl = _configuration["ModuleRegistry:Url"] ?? "http://localhost:5100";
        var apiUrl = _configuration["Mining:ApiBaseUrl"] ?? "http://localhost:7410";
        var webUrl = _configuration["Mining:UiEntryPoint"] ?? "http://localhost:5410";

        var request = new
        {
            ModuleId = "mining",
            Key = "mining",
            DisplayName = "Mining",
            Description = "Extraction sites, material extraction, equipment, and safety incidents",
            Version = "1.0.0",
            ApiBaseUrl = apiUrl,
            UiEntryPoint = $"{webUrl}/mining",
            Permissions = new List<string> { "mining.read", "mining.write", "mining.admin" },
            Capabilities = new List<string> { "extraction-sites", "material-extraction", "equipment", "safety-incidents" },
            HealthUrl = $"{apiUrl}/health",
            TenantMode = "tenant-per-database",
            SupportsMobile = false,
            NavigationItems = new List<object>
            {
                new { Label = "Dashboard", Route = "/mining" },
                new { Label = "Extraction Sites", Route = "/mining/sites" },
                new { Label = "Material Extraction", Route = "/mining/extractions" },
                new { Label = "Equipment", Route = "/mining/equipment" },
                new { Label = "Safety Incidents", Route = "/mining/safety" }
            }
        };

        try
        {
            var response = await _httpClient.PostAsJsonAsync($"{registryUrl}/api/modules/register", request);
            response.EnsureSuccessStatusCode();
            Console.WriteLine("✓ Successfully registered Mining module with Module Registry");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to register Mining with Module Registry: {ex.Message}");
        }
    }
}
