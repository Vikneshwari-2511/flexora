using Flexora.Application.Common.Exceptions;
using Flexora.Application.Common.Interfaces;
using Flexora.Domain.Entities.Businesses;
using Flexora.Domain.Entities.Tenants;
using Flexora.Domain.Enums;
using Flexora.Domain.ValueObjects;
using Flexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Flexora.IntegrationTests;

public sealed class PostgresTests
{
    private sealed class TestTenant : ICurrentTenantService
    {
        public Guid? TenantId { get; set; }
        public string? TenantSlug => null;
        public TenantRole? Role => null;
        public bool HasTenant => TenantId.HasValue;
        public Guid GetRequiredTenantId() => TenantId ?? throw new TenantAccessException();
    }

    private sealed class LocalPostgresFact : FactAttribute
    {
        public LocalPostgresFact()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("FLEXORA_TEST_CONNECTION")))
                Skip = "Set FLEXORA_TEST_CONNECTION to run against local flexora_test.";
        }
    }

    [LocalPostgresFact]
    public async Task ApiContext_RoundTripsProfileAndIsolatesTenants()
    {
        var cs = Environment.GetEnvironmentVariable("FLEXORA_TEST_CONNECTION")!;
        var target = new NpgsqlConnectionStringBuilder(cs);
        Assert.Equal("127.0.0.1", target.Host);
        Assert.Equal("flexora_test", target.Database);
        var current = new TestTenant();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseSetting("ConnectionStrings:Flexora", cs);
            host.ConfigureServices(services => services.AddSingleton<ICurrentTenantService>(current));
        });
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlexoraDbContext>();
        Assert.Equal("flexora_test", db.Database.GetDbConnection().Database);
        Assert.Equal("127.0.0.1", new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString()).Host);
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.GetAsync("/health/db");
        response.EnsureSuccessStatusCode();
        await using var transaction = await db.Database.BeginTransactionAsync();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.False(await db.Tenants.AnyAsync());
        var tenant = new Tenant("Demo", "test-" + Guid.NewGuid().ToString("N"));
        current.TenantId = tenant.Id;
        var category = new BusinessCategory("Studio", "TEST_" + Guid.NewGuid().ToString("N"));
        var profile = new BusinessProfile(tenant.Id, category.Id);
        profile.UpdateSocialLinks(new SocialLinks(website: "https://example.com"));
        profile.SetWorkingHours([new WorkingHours(DayOfWeek.Monday, new(9, 0), new(17, 0))]);
        profile.UpdateAddress(new BusinessAddress("Main Road", "Chennai", null, null, null));
        db.AddRange(tenant, category, profile);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var loaded = await db.BusinessProfiles.SingleAsync(p => p.Id == profile.Id);
        Assert.NotEqual(default, loaded.CreatedAt);
        Assert.Equal("Chennai", loaded.Address?.City);
        Assert.Equal("https://example.com/", loaded.SocialLinks?.Website);
        Assert.Single(loaded.WorkingHours);
        loaded.UpdateAddress(new BusinessAddress(null, "Madurai", null, null, null));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var updated = await db.BusinessProfiles.SingleAsync(p => p.Id == profile.Id);
        Assert.Equal("Madurai", updated.Address?.City);
        Assert.NotNull(updated.UpdatedAt);
        updated.UpdateAddress(null);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        updated = await db.BusinessProfiles.SingleAsync(p => p.Id == profile.Id);
        Assert.Null(updated.Address);
        current.TenantId = Guid.NewGuid();
        Assert.False(await db.BusinessProfiles.AnyAsync(p => p.Id == profile.Id));
        updated.UpdateAddress(new BusinessAddress(null, "Rejected", null, null, null));
        await Assert.ThrowsAsync<TenantAccessException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();
        current.TenantId = tenant.Id;
        updated = await db.BusinessProfiles.SingleAsync(p => p.Id == profile.Id);
        current.TenantId = Guid.NewGuid();
        updated.UpdateDescription("Rejected");
        await Assert.ThrowsAsync<TenantAccessException>(() => db.SaveChangesAsync());
        await transaction.RollbackAsync();
    }
}
