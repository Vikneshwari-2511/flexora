using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Flexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Flexora.API.Controllers;

[ApiController, Route("api/v1/webhooks/razorpay")]
public sealed class RazorpayWebhookController(FlexoraDbContext db, IConfiguration config) : ControllerBase
{
    // A dedicated test-mode webhook secret authenticates the exact bytes, independent of browser cookies.
    [HttpPost, AllowAnonymous, IgnoreAntiforgeryToken, RequestSizeLimit(131072)]
    public async Task<IActionResult> Receive(CancellationToken ct)
    {
        var secret = config["Razorpay:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(secret) || config["Razorpay:KeyId"]?.StartsWith("rzp_test_", StringComparison.Ordinal) != true)
            return StatusCode(503);

        var signature = Request.Headers["X-Razorpay-Signature"].ToString();
        if (signature.Length != 64 || !signature.All(Uri.IsHexDigit)) return Unauthorized();
        using var stream = new MemoryStream();
        await Request.Body.CopyToAsync(stream, ct);
        var body = stream.ToArray();
        var mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
        if (!CryptographicOperations.FixedTimeEquals(mac, Convert.FromHexString(signature))) return Unauthorized();

        JsonElement message;
        try { message = JsonSerializer.Deserialize<JsonElement>(body); }
        catch (JsonException) { return BadRequest(); }
        if (message.ValueKind != JsonValueKind.Object || !message.TryGetProperty("event", out var type)
            || type.ValueKind != JsonValueKind.String) return BadRequest();
        if (type.GetString() != "payment_link.paid") return NoContent();

        string provider;
        Guid record;
        long paid;
        try
        {
            var link = message.GetProperty("payload").GetProperty("payment_link").GetProperty("entity");
            provider = link.GetProperty("id").GetString() ?? "";
            if (link.GetProperty("status").GetString() != "paid" || link.GetProperty("currency").GetString() != "INR"
                || !provider.StartsWith("plink_", StringComparison.Ordinal)
                || !Guid.TryParseExact(link.GetProperty("reference_id").GetString(), "N", out record)
                || !link.GetProperty("amount_paid").TryGetInt64(out paid) || paid <= 0
                || !link.GetProperty("amount").TryGetInt64(out var amount) || amount != paid) return BadRequest();
        }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException) { return BadRequest(); }

        // No tenant supplied by the caller. Match the locally generated reference AND provider link.
        // A second delivery or concurrent verification cannot create another receipt.
        var updated = await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE studio_records SET status='Paid'
            WHERE id={record} AND provider={provider} AND kind='Payment'
                AND status='Pending' AND amount*100={paid}
            """, ct);
        if (updated == 1) return NoContent();
        var alreadyPaid = await db.Database.SqlQuery<int>($"""
            SELECT 1 AS "Value" FROM studio_records WHERE id={record} AND provider={provider}
              AND kind='Payment' AND status='Paid' AND amount*100={paid}
            """).AnyAsync(ct);
        return alreadyPaid ? NoContent() : Conflict();
    }
}