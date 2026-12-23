using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flexora.Domain.Entities.Businesses;
using Flexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Flexora.IntegrationTests;

public sealed class BrowserTests
{
    private const string Auth = "/api/v1/auth/";
    private const string Business = "/api/v1/business";

    private static async Task RefreshAsync(HttpClient client)
    {
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        var csrf = await client.GetFromJsonAsync<JsonElement>(Auth + "csrf");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", csrf.GetProperty("token").GetString());
    }

    private static async Task RegisterAndLogin(HttpClient client, string email)
    {
        var password = Guid.NewGuid().ToString("N") + "Aa1!";
        var account = new { firstName = "Tester", email, password };
        await RefreshAsync(client);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(Auth + "register", account)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(Auth + "login",
            new { email, password = "incorrect" })).StatusCode);
        var login = await client.PostAsJsonAsync(Auth + "login", account);
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        Assert.Contains(login.Headers.GetValues("Set-Cookie"), c => c.StartsWith("__Host-Flexora=")
            && c.Contains("httponly", StringComparison.OrdinalIgnoreCase)
            && c.Contains("secure", StringComparison.OrdinalIgnoreCase));
        await RefreshAsync(client);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Auth + "me")).StatusCode);
    }

    [PostgresTests.LocalPostgresFact]
    public async Task SessionsEnforceCsrfAndMembership()
    {
        var cs = Environment.GetEnvironmentVariable("FLEXORA_TEST_CONNECTION")!;
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(
            host => host.UseSetting("ConnectionStrings:Flexora", cs));
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlexoraDbContext>();
        var target = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
        Assert.Equal("127.0.0.1", target.Host);
        Assert.Equal("flexora_test", target.Database);
        Assert.Equal(55433, target.Port);
        var options = new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false };
        using var owner = factory.CreateClient(options);
        using var other = factory.CreateClient(options);
        var slug = "demo-" + Guid.NewGuid().ToString("N");
        var email = slug + "@example.com";
        var secondEmail = "second-" + email;
        var category = new BusinessCategory("Studio", Guid.NewGuid().ToString("N"));
        db.Add(category);
        await db.SaveChangesAsync();
        try
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync(Business)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(Auth + "login", new { email, password = "bad" })).StatusCode);
            await RegisterAndLogin(owner, email);
            await RegisterAndLogin(other, secondEmail);
            var request = new { name = "Demo", slug, categoryId = category.Id };
            var created = await owner.PostAsJsonAsync(Business, request);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var url = created.Headers.Location!;
            var result = await owner.GetFromJsonAsync<JsonElement>(url);
            Assert.Equal("Owner", result.GetProperty("role").GetString());
            Assert.Equal(category.Id, result.GetProperty("profile").GetProperty("businessCategoryId").GetGuid());
            Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(url)).StatusCode);
            Assert.Empty(await other.GetFromJsonAsync<JsonElement[]>(Business) ?? throw new InvalidOperationException());
            Assert.Equal(HttpStatusCode.Conflict, (await other.PostAsJsonAsync(Business, request)).StatusCode);
            var id = result.GetProperty("id").GetGuid();
            await db.TenantMembers.IgnoreQueryFilters().Where(m => m.TenantId == id)
                .ExecuteUpdateAsync(x => x.SetProperty(m => m.IsActive, false));
            Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync(url)).StatusCode);
            owner.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
            Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsync(Auth + "logout", null)).StatusCode);
            await RefreshAsync(owner);
            Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync(Auth + "logout", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync(Auth + "me")).StatusCode);
        }
        finally
        {
            var ids = db.Tenants.IgnoreQueryFilters().Where(t => t.Slug == slug).Select(t => t.Id);
            await db.BusinessProfiles.IgnoreQueryFilters().Where(p => ids.Contains(p.TenantId)).ExecuteDeleteAsync();
            await db.TenantMembers.IgnoreQueryFilters().Where(m => ids.Contains(m.TenantId)).ExecuteDeleteAsync();
            await db.Tenants.IgnoreQueryFilters().Where(t => t.Slug == slug).ExecuteDeleteAsync();
            await db.Users.Where(u => u.Email == email || u.Email == secondEmail).ExecuteDeleteAsync();
            await db.BusinessCategories.Where(c => c.Id == category.Id).ExecuteDeleteAsync();
        }
    }
}
