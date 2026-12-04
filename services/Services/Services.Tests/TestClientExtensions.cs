using System.Net.Http;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Services.Tests;

/// <summary>
/// Helper for creating <see cref="HttpClient"/> instances in integration tests that
/// automatically satisfy BusinessAsUsual.Infrastructure.Middleware.TenantResolutionMiddleware,
/// which requires tenant context (X-Company-Id / X-Tenant-Db headers, or equivalent JWT claims)
/// on every request that is not explicitly marked with AllowAnonymousTenantAttribute.
/// </summary>
internal static class TestClientExtensions
{
    public const string TestCompanyId = "11111111-1111-1111-1111-111111111111";
    public const string TestTenantDb = "TestTenantDb";
    public const string TestUserId = "22222222-2222-2222-2222-222222222222";

    public static HttpClient CreateTenantClient<TEntryPoint>(this WebApplicationFactory<TEntryPoint> factory)
        where TEntryPoint : class
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Company-Id", TestCompanyId);
        client.DefaultRequestHeaders.Add("X-Tenant-Db", TestTenantDb);
        client.DefaultRequestHeaders.Add("X-User-Id", TestUserId);
        return client;
    }
}
