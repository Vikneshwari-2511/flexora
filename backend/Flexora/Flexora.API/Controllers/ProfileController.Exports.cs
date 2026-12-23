using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Flexora.API.Controllers;

public sealed partial class ProfileController
{
    [HttpGet("export/{file}")]
    public async Task<IActionResult> Export(Guid id, string file, CancellationToken ct)
    {
        var profile = await OwnerProfile(id, ct);
        if (profile is null) return NotFound();
        if (file == "profile.json")
        {
            var data = new
            {
                version = 1, profile.IsPublished,
                content = PublicFields(profile, profile.Gallery.Count, true)
            };
            return File(JsonSerializer.SerializeToUtf8Bytes(data, JsonSerializerOptions.Web),
                "application/json", file);
        }
        if (file is not ("catalogue.csv" or "enquiries.csv")) return NotFound();

        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers.ContentDisposition = $"attachment; filename={file}";
        await using var writer = new StreamWriter(Response.Body, new UTF8Encoding(true), leaveOpen: true);
        writer.NewLine = "\r\n";
        if (file == "catalogue.csv")
        {
            await writer.WriteLineAsync("Id,Kind,Name,Description,PriceINR,Enabled,Available,ImageId");
            var items = db.CatalogueItems.AsNoTracking().Where(i => i.TenantId == id)
                .OrderBy(i => i.Id).AsAsyncEnumerable();
            await foreach (var i in items.WithCancellation(ct))
                await writer.WriteLineAsync(Csv(i.Id, i.Kind, i.Name, i.Description, i.Price,
                    i.IsEnabled, i.IsAvailable, i.ImageId));
        }
        else
        {
            await writer.WriteLineAsync("Id,CreatedAtUtc,Name,Email,Phone,Message,ItemId,ItemName,Status");
            var enquiries = db.Enquiries.AsNoTracking().Where(e => e.TenantId == id)
                .OrderBy(e => e.CreatedAt).ThenBy(e => e.Id).AsAsyncEnumerable();
            await foreach (var e in enquiries.WithCancellation(ct))
                await writer.WriteLineAsync(Csv(e.Id, e.CreatedAt.ToUniversalTime().ToString("O"),
                    e.Name, e.Email, e.Phone, e.Message, e.ItemId, e.ItemName, e.Status));
        }
        return new EmptyResult();
    }

    private static string Csv(params object?[] fields) => string.Join(",", fields.Select(value =>
    {
        var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        // Quoting alone does not prevent spreadsheet formula evaluation.
        var start = text.TrimStart();
        if (start.Length > 0 && "=+-@＝＋－＠".Contains(start[0]))
            text = "'" + text;
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }));
}
