using System.Threading.RateLimiting;
using Flexora.Application.Common.Interfaces;
using Flexora.Infrastructure.Identity;
using Flexora.Infrastructure.Persistence;
using Flexora.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<Flexora.API.LocalAssistant>();
builder.Services.AddHttpClient("test-payments").ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<CurrentTenantService>();
builder.Services.AddScoped<WebsiteAccess>();
builder.Services.AddSingleton<IMediaStorage>(services =>
{
    var root = services.GetRequiredService<IConfiguration>()["Media:Root"] ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AGAM", "Flexora", "media");
    if (!Path.IsPathFullyQualified(root)) throw new InvalidOperationException("Use an absolute media directory.");
    return new Flexora.Infrastructure.Storage.LocalMediaStorage(root);
});
builder.Services.AddScoped<ICurrentTenantService>(s => s.GetRequiredService<CurrentTenantService>());
builder.Services.AddScoped<TenantValidationInterceptor>();
builder.Services.AddScoped<AuditInterceptor>();

builder.Services.AddDbContext<FlexoraDbContext>((services, options) =>
{
    var connection = builder.Configuration.GetConnectionString("Flexora")
        ?? throw new InvalidOperationException("Set ConnectionStrings:Flexora in API user secrets.");
    options.UseNpgsql(connection)
        .AddInterceptors(services.GetRequiredService<TenantValidationInterceptor>(),
                         services.GetRequiredService<AuditInterceptor>());
});

builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
    options.User.RequireUniqueEmail = true)
    .AddEntityFrameworkStores<FlexoraDbContext>();

builder.Services.AddBrowserSessions();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // Each endpoint has a separate per-client quota. Do not trust raw forwarding headers.
    static RateLimitPartition<string> PerMinute(HttpContext http, int limit) =>
        RateLimitPartition.GetFixedWindowLimiter(
            http.Connection.RemoteIpAddress?.ToString() ?? "local",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    options.AddPolicy("register", http => PerMinute(http, 5));
    options.AddPolicy("login", http => PerMinute(http, 15));
    options.AddPolicy("enquiries", http => PerMinute(http, 10));
});
var app = builder.Build();
app.UseExceptionHandler();
var demo = app.Environment.IsEnvironment("LocalDemo");
if (demo)
{
    var connection = new Npgsql.NpgsqlConnectionStringBuilder(
        app.Configuration.GetConnectionString("Flexora"));
    if (connection.Host != "127.0.0.1" || connection.Port != 55435 ||
        connection.Database != "flexora_demo_test" || connection.Username != "flexora_demo")
        throw new InvalidOperationException("LocalDemo requires the dedicated loopback demo database.");
    app.Urls.Clear();
    app.Urls.Add("https://localhost:7443");
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<FlexoraDbContext>();
    await db.Database.MigrateAsync();
    await FeatureSeed.RunAsync(db);
    await CategorySeed.RunAsync(db);
}
if(args.Contains("--setup-test")){
    var target = new Npgsql.NpgsqlConnectionStringBuilder(app.Configuration.GetConnectionString("Flexora"));
    if(target.Database!="flexora_test" || target.Host!="127.0.0.1" || target.Port!=55433)
        throw new InvalidOperationException("Expected dedicated local test DB");
    await using var scope=app.Services.CreateAsyncScope();
    var db=scope.ServiceProvider.GetRequiredService<FlexoraDbContext>();
    await db.Database.MigrateAsync();
    await CategorySeed.RunAsync(db);
    await FeatureSeed.RunAsync(db);
    return;
}
if (args.Contains("--seed-features"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await FeatureSeed.RunAsync(scope.ServiceProvider.GetRequiredService<FlexoraDbContext>());
    return;
}
if (args.Contains("--seed-categories"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await CategorySeed.RunAsync(scope.ServiceProvider.GetRequiredService<FlexoraDbContext>());
    return;
}
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Flexora v1"));
    app.MapGet("/health/db", async (FlexoraDbContext db, CancellationToken ct) =>
    {
        try
        {
            await db.BusinessCategories.AnyAsync(ct);
            return Results.Ok(new { status = "ready" });
        }
        catch (System.Data.Common.DbException)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    });
}
if (app.Environment.IsProduction()) app.UseHsts();
app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    await next();
});
if (demo)
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
    foreach (var path in new[] { "/login", "/register", "/dashboard", "/platform", "/admin/login", "/admin/dashboard", "/site/{slug}" })
        app.MapFallbackToFile(path, "index.html");
}
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapPost("/api/v1/assistant", (AssistantRequest input, Flexora.API.LocalAssistant ai) =>
    input.Question is {Length:>0 and <=160} ? Results.Ok(new {intent=ai.Match(input.Question,input.Shop)}) : Results.BadRequest())
    .RequireRateLimiting("enquiries").WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(2048));
app.MapControllers().RequireAuthorization();
app.Run();

public partial class Program { }
public record AssistantRequest(string Question,bool Shop);
