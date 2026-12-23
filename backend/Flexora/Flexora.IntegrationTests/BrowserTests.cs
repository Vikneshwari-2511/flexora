using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flexora.Domain.Entities.Businesses;
using Flexora.Infrastructure.Persistence;
using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Enums;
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

    private static async Task VerifySubscriptions(HttpClient owner, HttpClient other, Guid id, FlexoraDbContext db)
    {
        var path = "/api/v1/subscriptions/" + id;
        var catalogue = await owner.GetFromJsonAsync<JsonElement[]>("/api/v1/subscriptions/catalogue");
        Assert.Contains(catalogue!, item => item.GetProperty("code").GetString() == "WEBSITE");
        var basic = new[] { "WEBSITE" };
        var plus = new[] { "WEBSITE", "EXTENDED_GALLERY" };
        async Task<HttpResponseMessage> Quote(string[] codes) =>
            await owner.PostAsJsonAsync(path + "/preview", new { codes });
        async Task<HttpResponseMessage> Confirm(string[] codes, string token) =>
            await owner.PostAsJsonAsync(path + "/confirm", new { codes, token });
        async Task<string> Preview(string[] codes, decimal expected)
        {
            var response = await Quote(codes);
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(expected, body.GetProperty("preview").GetProperty("newAmount").GetDecimal());
            return body.GetProperty("token").GetString()!;
        }
        async Task Check(decimal amount, int max)
        {
            var state = await owner.GetFromJsonAsync<JsonElement>(path);
            Assert.Equal(amount, state.GetProperty("totalAmount").GetDecimal());
            var limit = state.GetProperty("limits").EnumerateArray()
                .Single(l => l.GetProperty("limitCode").GetString() == "MAX_GALLERY_IMAGES");
            Assert.Equal(max, limit.GetProperty("maximum").GetInt32());
            Assert.Equal(max == 50, state.GetProperty("enabled").EnumerateArray()
                .Any(x => x.GetString() == "EXTENDED_GALLERY"));
        }
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync(path + "/preview", new { codes = plus })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Quote(["EXTENDED_GALLERY"])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Quote(["WEBSITE", "website"])).StatusCode);
        // Simulate a catalogue change without modifying shared demo prices.
        var fixture = new Feature("TEST_" + Guid.NewGuid().ToString("N"), "Test add-on", FeatureCategory.Website);
        fixture.Activate();
        fixture.AddPrice(20, BillingCycle.Monthly, DateTimeOffset.UtcNow.AddMinutes(-1));
        db.Features.Add(fixture);
        await db.SaveChangesAsync();
        try
        {
            string[] selection = ["WEBSITE", fixture.Code];
            var previous = await Preview(selection, 219);
            await db.FeaturePrices.Where(p => p.FeatureId == fixture.Id)
                .ExecuteUpdateAsync(x => x.SetProperty(p => p.Amount, 30m));
            Assert.Equal(HttpStatusCode.Conflict, (await Confirm(selection, previous)).StatusCode);
            await Preview(selection, 229);
        }
        finally
        {
            await db.FeaturePrices.Where(p => p.FeatureId == fixture.Id).ExecuteDeleteAsync();
            await db.Features.Where(f => f.Id == fixture.Id).ExecuteDeleteAsync();
        }
        var token = await Preview(basic, 199);
        Assert.Equal("None", (await owner.GetFromJsonAsync<JsonElement>(path)).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Confirm(plus, token)).StatusCode);
        (await Confirm(basic, token)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await Confirm(basic, token)).StatusCode);
        await Check(199, 10);
        var upgrade = await Preview(plus, 248);
        await Check(199, 10);
        (await Confirm(plus, upgrade)).EnsureSuccessStatusCode();
        await Check(248, 50);
        (await Confirm(basic, await Preview(basic, 199))).EnsureSuccessStatusCode();
        await Check(199, 10);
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
            await VerifySubscriptions(owner, other, id, db);
            Assert.Equal(3, await db.SubscriptionHistories.IgnoreQueryFilters().CountAsync(h => h.TenantId == id));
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
            await db.SubscriptionHistories.IgnoreQueryFilters().Where(h => ids.Contains(h.TenantId)).ExecuteDeleteAsync();
            await db.SubscriptionItems.IgnoreQueryFilters().Where(i => ids.Contains(i.TenantId)).ExecuteDeleteAsync();
            await db.Subscriptions.IgnoreQueryFilters().Where(s => ids.Contains(s.TenantId)).ExecuteDeleteAsync();
            await db.BusinessProfiles.IgnoreQueryFilters().Where(p => ids.Contains(p.TenantId)).ExecuteDeleteAsync();
            await db.TenantMembers.IgnoreQueryFilters().Where(m => ids.Contains(m.TenantId)).ExecuteDeleteAsync();
            await db.Tenants.IgnoreQueryFilters().Where(t => t.Slug == slug).ExecuteDeleteAsync();
            await db.Users.Where(u => u.Email == email || u.Email == secondEmail).ExecuteDeleteAsync();
            await db.BusinessCategories.Where(c => c.Id == category.Id).ExecuteDeleteAsync();
        }
    }
}
