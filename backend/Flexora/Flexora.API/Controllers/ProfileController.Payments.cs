using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Net.Http.Headers;
using System.Text;

namespace Flexora.API.Controllers;
public sealed partial class ProfileController
{
    [AllowAnonymous,HttpPost("~/api/v1/public/{slug}/pay/{itemId:guid}"),EnableRateLimiting("enquiries")]
    public async Task<IActionResult> Pay(string slug,Guid itemId,[FromServices] IConfiguration config,
        [FromServices] IHttpClientFactory factory,CancellationToken ct)
    {
        var p=await db.BusinessProfiles.IgnoreQueryFilters().AsNoTracking().Include(x=>x.Tenant)
            .SingleOrDefaultAsync(x=>x.IsPublished && x.Tenant.Slug==slug && x.Tenant.Status==Domain.Enums.TenantStatus.Active,ct);
        if(p==null)return NotFound();
        var plan=await access.MediaPlanAsync(p.Tenant,ct);
        if(!plan.Payment)return NotFound();
        var item=(await PublishedItems(p.TenantId,plan.CatalogueLimit,ct)).SingleOrDefault(x=>x.Id==itemId && x.IsAvailable);
        if(item?.Price is not decimal price || price<1 || price>9999999)return BadRequest("Choose an available priced item.");
        using var client=Gateway(config,factory);
        if(client==null)return BadRequest("Razorpay test keys have not been configured.");
        var id=Guid.NewGuid();
        var amount=checked((long)(price*100));
        using var response=await client.PostAsJsonAsync("payment_links",new {
            amount,currency="INR",reference_id=id.ToString("N"),description=item.Name,accept_partial=false
        },ct);
        if(!response.IsSuccessStatusCode)return BadRequest("Razorpay could not create a test link.");
        var link=await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        if(!Uri.TryCreate(link.GetProperty("short_url").GetString(),UriKind.Absolute,out var uri) ||
            uri.Scheme!="https" || uri.Host is not ("rzp.io" or "rzp.io.in" or "razorpay.com" or "rzp.to" or "rzp.in"))return StatusCode(502);
        var provider=link.GetProperty("id").GetString();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO studio_records(id,tenant_id,kind,label,due,amount,status,provider)
            VALUES({id},{p.TenantId},'Payment',{item.Name},now(),{price},'Pending',{provider})
            """,ct);
        return Ok(new {url=uri.AbsoluteUri});
    }

    public sealed record Charge(decimal Amount, decimal ExpectedPaid, bool Online);
    [HttpPost("bridal/{booking:guid}/receipts")]
    public async Task<IActionResult> Receipt(Guid id, Guid booking, Charge input,
        [FromServices] IConfiguration config, [FromServices] IHttpClientFactory factory, CancellationToken ct)
    {
        var profile = await OwnerProfile(id,ct);
        if(profile?.BusinessCategory.Code != "BRIDAL") return NotFound();
        var plan = await access.MediaPlanAsync(profile.Tenant,ct);
        if(!plan.Enabled || !plan.Payment) return Forbid();
        var price = input.Amount;
        if(price < 1 || price > 9999999 || decimal.Round(price,2)!=price) return BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var totals = await db.Database.SqlQuery<decimal>($"""
            SELECT amount AS "Value" FROM studio_records WHERE tenant_id={id} AND id={booking}
                AND kind='Appointment' AND status IN ('Booked','Completed') FOR UPDATE
            """).ToListAsync(ct);
        if(totals.Count!=1) return Conflict();
        var paid = await db.Database.SqlQuery<decimal>($"""
            SELECT COALESCE(sum(amount),0) AS "Value" FROM studio_records
            WHERE tenant_id={id} AND appointment_id={booking} AND status IN ('Pending','Paid')
            """).SingleAsync(ct);
        if(paid!=input.ExpectedPaid || paid+price>totals[0]) return Conflict(new {error="Check balance and refresh the booking."});
        if(await db.Database.SqlQuery<int>($"SELECT 1 AS \"Value\" FROM studio_records WHERE appointment_id={booking} AND status='Pending'").AnyAsync(ct))
            return Conflict();
        var payment=Guid.NewGuid();
        string? provider=null, url=null;
        if(input.Online)
        {
            using var client=Gateway(config,factory);
            if(client==null)return BadRequest(new {error="Configure Razorpay test keys first."});
            using var response=await client.PostAsJsonAsync("payment_links",new {
                amount=(long)(price*100),currency="INR",reference_id=payment.ToString("N"),
                description="Bridal appointment",accept_partial=false
            },ct);
            if(!response.IsSuccessStatusCode)return BadRequest(new {error="Test link creation failed."});
            var link=await response.Content.ReadFromJsonAsync<JsonElement>(ct);
            if(!Uri.TryCreate(link.GetProperty("short_url").GetString(),UriKind.Absolute,out var uri) ||
                uri.Scheme!="https" || uri.Host is not ("rzp.io" or "rzp.io.in" or "razorpay.com" or "rzp.to" or "rzp.in"))return StatusCode(502);
            url=uri.AbsoluteUri;
            provider=link.GetProperty("id").GetString();
        }
        var state=input.Online?"Pending":"Paid";
        var label=(input.Online?"Test link":"Manual receipt")+" · "+booking.ToString("N")[..8];
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO studio_records(id,tenant_id,kind,label,due,amount,status,provider,appointment_id,checkout)
            VALUES({payment},{id},'Payment',{label},now(),{price},{state},{provider},{booking},{url})
            """,ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }
    private static HttpClient? Gateway(IConfiguration config,IHttpClientFactory factory)
    {
        var key=config["Razorpay:KeyId"];
        var secret=config["Razorpay:KeySecret"];
        if(key?.StartsWith("rzp_test_",StringComparison.Ordinal)!=true||string.IsNullOrWhiteSpace(secret))return null;
        var client=factory.CreateClient("test-payments");
        client.BaseAddress=new Uri("https://api.razorpay.com/v1/");
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Basic",Convert.ToBase64String(Encoding.UTF8.GetBytes(key+":"+secret)));
        return client;
    }

    [HttpPost("payments/{record:guid}/verify")]
    public async Task<IActionResult> Verify(Guid id,Guid record,[FromQuery] bool background,[FromServices] IConfiguration config,
        [FromServices] IHttpClientFactory factory,CancellationToken ct)
    {
        if(await OwnerProfile(id,ct)==null)return NotFound();
        var provider=await db.Database.SqlQuery<string>($"SELECT provider AS \"Value\" FROM studio_records WHERE tenant_id={id} AND id={record} AND kind='Payment'").SingleOrDefaultAsync(ct);
        if(provider==null)return NotFound();
        if(background && await db.Database.SqlQuery<int>($"SELECT 1 AS \"Value\" FROM studio_records WHERE tenant_id={id} AND id={record} AND status='Paid'").AnyAsync(ct))
            return NoContent();
        using var client=Gateway(config,factory);
        if(client==null)return BadRequest("Missing test keys.");
        using var response=await client.GetAsync("payment_links/"+Uri.EscapeDataString(provider),ct);
        if(!response.IsSuccessStatusCode)return StatusCode(502);
        var link=await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        if(background && link.GetProperty("status").GetString()!="paid")return Ok(new { pending=true });
        if(link.GetProperty("status").GetString()!="paid" || link.GetProperty("id").GetString()!=provider ||
           link.GetProperty("reference_id").GetString()!=record.ToString("N")||link.GetProperty("currency").GetString()!="INR")
            return BadRequest("Test payment not confirmed.");
        var paid=link.GetProperty("amount_paid").GetInt64();
        return await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE studio_records SET status='Paid' WHERE id={record} AND tenant_id={id} AND amount*100={paid}",ct)==1?NoContent():Conflict();
    }
}