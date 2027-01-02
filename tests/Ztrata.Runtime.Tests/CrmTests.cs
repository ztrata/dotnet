using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CRM.Models;
using CRM.Routes.Companies;
using CRM.Routes.Companies.Contacts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Ztrata.Runtime.Tests;

public class CrmTests(CrmTests.App app) : IClassFixture<CrmTests.App>
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Home_Page_Responds()
    {
        using var client = app.CreateClient();

        var home = await client.GetFromJsonAsync<JsonElement>("/", Token);
        Assert.Equal("CRM", home.GetProperty("name").GetString());
        Assert.Equal("/companies", home.GetProperty("companies").GetString());
    }

    [Fact]
    public async Task Companies_Can_Be_Created_Found_Updated_And_Deleted()
    {
        using var client = app.CreateClient();

        var created = await client.PostAsJsonAsync("/companies", new CompanyDetails("Ada"), Token);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location;

        var company = await client.GetFromJsonAsync<Company>(url, Token);
        Assert.Equal("Ada", company!.Name);
        Assert.Contains(await GetCompaniesAsync(client), found => found.Id == company.Id);

        var updated = await client.PutAsJsonAsync(url, new CompanyDetails("Ada Consulting"), Token);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("Ada Consulting", (await client.GetFromJsonAsync<Company>(url, Token))!.Name);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(url, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url, Token)).StatusCode);
        Assert.DoesNotContain(await GetCompaniesAsync(client), found => found.Id == company.Id);
    }

    [Fact]
    public async Task Companies_Need_A_Name()
    {
        using var client = app.CreateClient();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/companies", new CompanyDetails(""), Token)).StatusCode);
    }

    [Fact]
    public async Task Contacts_Can_Be_Created_Found_Updated_And_Deleted()
    {
        using var client = app.CreateClient();
        var company = await CreateCompanyAsync(client, "Ada");

        var created = await client.PostAsJsonAsync($"{company}/contacts", new ContactDetails("Ada Lovelace", "ada@example.test"), Token);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location;

        var contact = await client.GetFromJsonAsync<Contact>(url, Token);
        Assert.Equal(("Ada Lovelace", "ada@example.test"), (contact!.Name, contact.Email));
        Assert.Equal(contact.Id, Assert.Single(await GetContactsAsync(client, company)).Id);

        var updated = await client.PutAsJsonAsync(url, new ContactDetails("Ada Lovelace", "ada@consulting.example"), Token);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("ada@consulting.example", (await client.GetFromJsonAsync<Contact>(url, Token))!.Email);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(url, Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url, Token)).StatusCode);
        Assert.Empty(await GetContactsAsync(client, company));
    }

    [Fact]
    public async Task Contacts_Are_Only_Found_Under_Their_Own_Company()
    {
        using var client = app.CreateClient();
        var company = await CreateCompanyAsync(client, "Ada");
        var other = await CreateCompanyAsync(client, "Grace");

        var created = await client.PostAsJsonAsync($"{company}/contacts", new ContactDetails("Ada Lovelace", "ada@example.test"), Token);
        var contact = await created.Content.ReadFromJsonAsync<Contact>(Token);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"{company}/contacts/{contact!.Id}", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{other}/contacts/{contact.Id}", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"{other}/contacts/{contact.Id}", Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(
            $"{other}/contacts/{contact.Id}", new ContactDetails("Ada", "wrong@example.test"), Token)).StatusCode);
        Assert.Empty(await GetContactsAsync(client, other));
    }

    [Fact]
    public async Task Contacts_Need_A_Valid_Email_And_A_Company()
    {
        using var client = app.CreateClient();
        var company = await CreateCompanyAsync(client, "Ada");

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"{company}/contacts", new ContactDetails("Ada", "invalid"), Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/companies/999/contacts", new ContactDetails("Ada", "ada@example.test"), Token)).StatusCode);
    }

    /// <summary>Creates a company and returns its URL.</summary>
    private static async Task<Uri> CreateCompanyAsync(HttpClient client, string name)
    {
        var created = await client.PostAsJsonAsync("/companies", new CompanyDetails(name), Token);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return created.Headers.Location!;
    }

    private static async Task<List<Contact>> GetContactsAsync(HttpClient client, Uri company) =>
        (await client.GetFromJsonAsync<List<Contact>>($"{company}/contacts", Token))!;

    private static async Task<List<Company>> GetCompaniesAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<Company>>("/companies", Token))!;

    /// <summary>Runs the sample with a database in memory, rather than its usual file.</summary>
    public sealed class App : WebApplicationFactory<Program>
    {
        private readonly string _connectionString = $"Data Source=crm-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        private readonly SqliteConnection _connection;

        public App()
        {
            // The database lasts for as long as a connection to it is open.
            _connection = new SqliteConnection(_connectionString);
            _connection.Open();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseSetting("ConnectionStrings:CRM", _connectionString);

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _connection.Dispose();
            }
        }
    }
}
