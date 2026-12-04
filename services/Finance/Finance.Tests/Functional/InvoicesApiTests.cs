using System.Net;
using System.Net.Http.Json;
using Finance.Application.DTOs;

namespace Finance.Tests.Functional;

public class InvoicesApiTests : IClassFixture<FinanceApiFactory>
{
    private readonly FinanceApiFactory _factory;
    private static readonly Guid TestCompanyId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private const string TestTenantDb = "TestTenant";

    public InvoicesApiTests(FinanceApiFactory factory) => _factory = factory;

    private HttpClient CreateClientWithTenantHeaders()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Company-Id", TestCompanyId.ToString());
        client.DefaultRequestHeaders.Add("X-Tenant-Db", TestTenantDb);
        return client;
    }

    [Trait("Category", "Functional")]
    [Fact]
    public async Task GetInvoices_ReturnsOk()
    {
        var client = CreateClientWithTenantHeaders();

        var response = await client.GetAsync("/api/invoices");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var invoices = await response.Content.ReadFromJsonAsync<List<InvoiceDto>>();
        Assert.NotNull(invoices);
    }

    [Trait("Category", "Functional")]
    [Fact]
    public async Task GetMobileUiSpec_ReturnsFinanceSpec()
    {
        var client = CreateClientWithTenantHeaders();

        var response = await client.GetAsync("/api/finance/mobile/ui-spec");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("invoice-list", body);
    }

    [Trait("Category", "Functional")]
    [Fact]
    public async Task CreateInvoice_ReturnsCreated()
    {
        var client = CreateClientWithTenantHeaders();

        var response = await client.PostAsJsonAsync("/api/invoices", new CreateInvoiceRequest
        {
            CustomerName = "Functional Co",
            LineItems = new List<CreateInvoiceLineItemRequest>
            {
                new() { Description = "Test", Quantity = 1, UnitPrice = 99m }
            }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}

