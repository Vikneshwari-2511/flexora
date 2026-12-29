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
    private static async Task CheckWebhook(HttpClient client, FlexoraDbContext db, Guid tenant,
        Microsoft.Extensions.Configuration.IConfiguration config)
    {
        const string endpoint = "/api/v1/webhooks/razorpay";
        var secret = Guid.NewGuid().ToString("N");
        var oldKey = config["Razorpay:KeyId"];
        var oldSecret = config["Razorpay:WebhookSecret"];
        var record = Guid.NewGuid();
        var provider = "plink_" + record.ToString("N");
        async Task<HttpStatusCode> Send(int amount, bool valid)
        {
            var entity = new { id = provider, reference_id = record.ToString("N"), amount, amount_paid = amount, status = "paid", currency = "INR" };
            var body = JsonSerializer.SerializeToUtf8Bytes(new { @event = "payment_link.paid", payload = new { payment_link = new { entity } } });
            using var content = new ByteArrayContent(body);
            var mac = System.Security.Cryptography.HMACSHA256.HashData(System.Text.Encoding.UTF8.GetBytes(valid ? secret : "wrong"), body);
            content.Headers.Add("X-Razorpay-Signature", Convert.ToHexString(mac));
            using var response = await client.PostAsync(endpoint, content);
            return response.StatusCode;
        }
        try
        {
            config["Razorpay:KeyId"] = "rzp_test_fixture";
            config["Razorpay:WebhookSecret"] = secret;
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO studio_records(id,tenant_id,kind,label,due,amount,status,provider) VALUES({record},{tenant},'Payment','Webhook fixture',now(),3000,'Pending',{provider})");
            Assert.Equal(HttpStatusCode.Unauthorized, await Send(300000, false));
            Assert.Equal(HttpStatusCode.Conflict, await Send(300001, true));
            Assert.Equal(HttpStatusCode.NoContent, await Send(300000, true));
            Assert.Equal(HttpStatusCode.NoContent, await Send(300000, true));
            Assert.Equal(1, await db.Database.SqlQuery<int>($"SELECT 1 AS \"Value\" FROM studio_records WHERE id={record} AND status='Paid'").CountAsync());
        }
        finally
        {
            config["Razorpay:KeyId"] = oldKey;
            config["Razorpay:WebhookSecret"] = oldSecret;
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM studio_records WHERE id={record} AND tenant_id={tenant}");
        }
    }
    private const string Auth = "/api/v1/auth/";
    private const string Business = "/api/v1/business";

    private static async Task RefreshAsync(HttpClient client)
    {
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        var csrf = await client.GetFromJsonAsync<JsonElement>(Auth + "csrf");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", csrf.GetProperty("token").GetString());
    }

    private static async Task<string> RegisterAndLogin(HttpClient client, string email)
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
        return password;
    }

    private static async Task<HttpResponseMessage> Upload(HttpClient client, Guid id,
        string kind = "gallery", bool valid = true, string? url = null)
    {
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
        using var body = new MultipartFormDataContent();
        var file = new ByteArrayContent(valid ? png : "not an image"u8.ToArray());
        file.Headers.ContentType = new("image/png");
        body.Add(file, "file", "../ignored.png");
        return await client.PostAsync(url ?? $"{Business}/{id}/profile/media/{kind}", body);
    }

    private static async Task VerifyUploads(HttpClient owner, HttpClient other, Guid id)
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Upload(other, id)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload(owner, id, valid: false)).StatusCode);
        var old = (await Upload(owner, id, "logo")).EnsureSuccessStatusCode().Headers.Location!;
        var logo = (await Upload(owner, id, "logo")).EnsureSuccessStatusCode().Headers.Location!;
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync(old)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(logo)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync(logo)).StatusCode);
        Assert.Equal("image/webp", (await owner.GetAsync(logo)).Content.Headers.ContentType?.MediaType);
        for (var i = 0; i < 8; i++) (await Upload(owner, id)).EnsureSuccessStatusCode();
        var competing = await Task.WhenAll(Upload(owner, id), Upload(owner, id));
        Assert.All(competing, r=>Assert.Equal(HttpStatusCode.Created,r.StatusCode));
    }

    private static async Task VerifyTwoOwners(HttpClient first, HttpClient second, Guid firstId, Guid secondId)
    {
        foreach (var (client, own, foreign) in new[] { (first, firstId, secondId), (second, secondId, firstId) })
        {
            var list = await client.GetFromJsonAsync<JsonElement[]>(Business);
            Assert.Equal(own, Assert.Single(list!).GetProperty("id").GetGuid());
            var profile = $"{Business}/{own}/profile";
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(profile)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await Upload(client, own)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{Business}/{foreign}/profile")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/subscriptions/{foreign}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/enquiries/{foreign}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync($"{Business}/{foreign}/profile/publish", null)).StatusCode);
        }

        var codes = new[] { "WEBSITE" };
        var path = "/api/v1/subscriptions/";
        var quote = await first.PostAsJsonAsync(path + firstId + "/preview", new { codes });
        var token = (await quote.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        var replay = await second.PostAsJsonAsync(path + secondId + "/confirm", new { codes, token });
        Assert.Equal(HttpStatusCode.Conflict, replay.StatusCode);
        var unchanged = await second.GetFromJsonAsync<JsonElement>(path + secondId);
        Assert.Equal("None", unchanged.GetProperty("status").GetString());
    }

    private static async Task VerifySubscriptions(HttpClient owner, HttpClient other, Guid id, FlexoraDbContext db)
    {
        var path = "/api/v1/subscriptions/" + id;
        var catalogue = await owner.GetFromJsonAsync<JsonElement[]>("/api/v1/subscriptions/catalogue");
        Assert.Contains(catalogue!, item => item.GetProperty("code").GetString() == "WEBSITE");
        var basic = new[] { "WEBSITE" };
        var plus = new[] { "WEBSITE", "ONLINE_PAYMENT" };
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
        async Task Check(decimal amount, bool payment)
        {
            var state = await owner.GetFromJsonAsync<JsonElement>(path);
            Assert.Equal(amount, state.GetProperty("totalAmount").GetDecimal());
            Assert.DoesNotContain(state.GetProperty("limits").EnumerateArray(), l => l.GetProperty("limitCode").GetString() == "MAX_GALLERY_IMAGES");
            Assert.Equal(payment, state.GetProperty("enabled").EnumerateArray()
                .Any(x => x.GetString() == "ONLINE_PAYMENT"));
        }
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync(path + "/preview", new { codes = plus })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Quote(["ONLINE_PAYMENT"])).StatusCode);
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
        await Check(199, false);
        await VerifyUploads(owner, other, id);
        var upgrade = await Preview(plus, 298);
        await Check(199, false);
        (await Confirm(plus, upgrade)).EnsureSuccessStatusCode();
        await Check(298, true);
        (await Upload(owner, id)).EnsureSuccessStatusCode();
        (await Confirm(basic, await Preview(basic, 199))).EnsureSuccessStatusCode();
        await Check(199, false);
    }

    private static async Task VerifyCatalogue(HttpClient owner, HttpClient other, HttpClient visitor,
        Guid id, string slug)
    {
        var path = $"{Business}/{id}/catalogue";
        var site = $"/api/v1/public/{slug}/catalogue";
        var cake = new { kind = "Product", name = "Cake", price = 499.50m, isEnabled = true, isAvailable = false };
        var service = new { kind = "Service", name = "Consultation", isEnabled = false, isAvailable = true };
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync(path, cake)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(path)).StatusCode);
        var created = await owner.PostAsJsonAsync(path, cake);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var key = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var item = $"{path}/{key}";
        var image = item + "/image";
        var publicImage = $"{site}/{key}/image";
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync(item)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Upload(owner, id, url: image)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(image)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(publicImage)).StatusCode);
        var card = Assert.Single((await visitor.GetFromJsonAsync<JsonElement[]>(site))!);
        Assert.False(card.GetProperty("isAvailable").GetBoolean());
        Assert.Equal(499.50m, card.GetProperty("price").GetDecimal());
        Assert.Equal(publicImage, card.GetProperty("imageUrl").GetString());
        Assert.False(card.TryGetProperty("tenantId", out _));
        var combined = await visitor.GetFromJsonAsync<JsonElement>($"/api/v1/public/{slug}?includeCatalogue=true");
        Assert.Equal(card.GetRawText(), Assert.Single(combined.GetProperty("items").EnumerateArray()).GetRawText());
        Assert.Equal(slug, combined.GetProperty("site").GetProperty("slug").GetString());
        var bundle = $"{Business}/{id}/profile?includeCatalogue=true";
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(bundle)).StatusCode);
        var dashboard = await owner.GetFromJsonAsync<JsonElement>(bundle);
        Assert.Equal(key, Assert.Single(dashboard.GetProperty("catalogue").GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
        var submit = $"/api/v1/public/{slug}/enquiries";
        var inbox = $"/api/v1/enquiries/{id}";
        var general = new { name = "Guest", phone = "+919000000000", message = "வணக்கம்" };
        var question = new { name = "Guest", email = "guest@example.com", message = "When available?", itemId = key };
        Assert.Equal(HttpStatusCode.BadRequest, (await visitor.PostAsJsonAsync(submit, general)).StatusCode);
        await RefreshAsync(visitor);
        Assert.Equal(HttpStatusCode.BadRequest, (await visitor.PostAsJsonAsync(submit,
            new { name = "Guest", message = "Missing contact" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await visitor.PostAsJsonAsync(submit,
            new { general.name, general.phone, general.message, website = "spam" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await visitor.PostAsJsonAsync(submit, general)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await visitor.PostAsJsonAsync(submit, question)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(inbox)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(inbox)).StatusCode);
        var exports = $"{Business}/{id}/profile/export/";
        foreach (var file in new[] { "profile.json", "catalogue.csv", "enquiries.csv" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(exports + file)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(exports + file)).StatusCode);
            using var download = await owner.GetAsync(exports + file);
            download.EnsureSuccessStatusCode();
            Assert.True(download.Headers.CacheControl?.NoStore);
            Assert.Equal("attachment", download.Content.Headers.ContentDisposition?.DispositionType);
        }
        var exported = await owner.GetFromJsonAsync<JsonElement>(exports + "profile.json");
        Assert.Equal(slug, exported.GetProperty("content").GetProperty("slug").GetString());
        var products = await owner.GetStringAsync(exports + "catalogue.csv");
        Assert.Contains("Cake", products);
        Assert.Contains("499.5", products);
        var leads = await owner.GetStringAsync(exports + "enquiries.csv");
        Assert.Contains("வணக்கம்", leads);
        Assert.Contains("guest@example.com", leads);
        Assert.Contains("'+919000000000", leads);
        var otherId = Assert.Single((await other.GetFromJsonAsync<JsonElement[]>(Business))!).GetProperty("id").GetGuid();
        var empty = await other.GetStringAsync($"{Business}/{otherId}/profile/export/enquiries.csv");
        Assert.Single(empty.Split('\n', StringSplitOptions.RemoveEmptyEntries));
        var saved = await owner.GetFromJsonAsync<JsonElement>(inbox + "?status=New");
        Assert.Equal(2, saved.GetProperty("total").GetInt32());
        var product = saved.GetProperty("items").EnumerateArray().Single(e => e.GetProperty("itemName").GetString() == "Cake");
        var update = $"{inbox}/{product.GetProperty("id").GetGuid()}/status";
        Assert.Equal(HttpStatusCode.NotFound, (await other.PatchAsJsonAsync(update, new { status = "Closed" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PatchAsJsonAsync(update, new { status = "Invalid" })).StatusCode);
        foreach (var status in new[] { "Contacted", "Converted", "Closed" })
            Assert.Equal(HttpStatusCode.NoContent, (await owner.PatchAsJsonAsync(update, new { status })).StatusCode);
        (await owner.PutAsJsonAsync(item, service)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.PostAsJsonAsync(submit, question)).StatusCode);
        Assert.Empty((await visitor.GetFromJsonAsync<JsonElement[]>(site))!);
        var hiddenSite = await visitor.GetFromJsonAsync<JsonElement>($"/api/v1/public/{slug}?includeCatalogue=true");
        Assert.Empty(hiddenSite.GetProperty("items").EnumerateArray());
        var retained = await owner.GetFromJsonAsync<JsonElement>(bundle);
        Assert.False(Assert.Single(retained.GetProperty("catalogue").GetProperty("items").EnumerateArray()).GetProperty("isEnabled").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(publicImage)).StatusCode);
        var state = await owner.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal(5, state.GetProperty("limit").GetInt32());
        Assert.Equal("Service", state.GetProperty("items")[0].GetProperty("kind").GetString());
        Assert.Equal(JsonValueKind.Null, state.GetProperty("items")[0].GetProperty("price").ValueKind);
        for (int i = 0; i < 3; i++) (await owner.PostAsJsonAsync(path, cake)).EnsureSuccessStatusCode();
        var race = await Task.WhenAll(owner.PostAsJsonAsync(path, cake), owner.PostAsJsonAsync(path, cake));
        Assert.Single(race, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Single(race, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync(image)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync(image)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync(item)).StatusCode);
        var closed = await owner.GetFromJsonAsync<JsonElement>(inbox + "?status=Closed&size=1");
        Assert.Equal("Cake", closed.GetProperty("items")[0].GetProperty("itemName").GetString());
        Assert.Equal(HttpStatusCode.Created, (await owner.PostAsJsonAsync(path, cake)).StatusCode);
    }

    private static async Task VerifyWebsite(HttpClient bridalGuest, HttpClient owner, HttpClient other, HttpClient visitor,
        FlexoraDbContext db, Guid id, string slug, Guid categoryId, string login)
    {
        var path = $"{Business}/{id}/profile";
        var site = "/api/v1/public/" + slug;
        var data = new
        {
            name = "Chennai Studio", categoryId, description = "வணக்கம்", email = "hello@example.com",
            phone = "+919000000001", whatsAppNumber = "+919000000002",
            address = new { city = "Chennai", country = "India" },
            socialLinks = new { instagram = "https://instagram.com/example" },
            timeZone = "Asia/Kolkata",
            workingHours = new[] { new { day = 1, openingTime = "09:00:00", closingTime = "17:00:00" } }
        };
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PutAsJsonAsync(path, data)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsync(path + "/publish", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsJsonAsync(path, data)).StatusCode);
        var invalid = new { name = "Rejected", categoryId, data.timeZone, data.workingHours,
            socialLinks = new { website = "http://example.com" } };
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsJsonAsync(path, invalid)).StatusCode);
        var preview = await owner.GetFromJsonAsync<JsonElement>(path);
        Assert.False(preview.GetProperty("isPublished").GetBoolean());
        var stored = preview.GetProperty("gallery").EnumerateArray().Select(x => x.GetGuid()).ToArray();
        Assert.Equal(11, stored.Length);

        Assert.Equal("Chennai Studio", preview.GetProperty("content").GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(site)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync(path + "/publish", null)).StatusCode);
        var directoryPath = "/api/v1/directory?search=" + slug;
        var directory = await visitor.GetFromJsonAsync<JsonElement>(directoryPath);
        var listing = Assert.Single(directory.GetProperty("items").EnumerateArray());
        Assert.Equal(slug, listing.GetProperty("slug").GetString());
        Assert.False(listing.TryGetProperty("tenantId", out _));
        Assert.False(listing.TryGetProperty("email", out _));
        await VerifyCatalogue(owner, other, visitor, id, slug);
        var page = await visitor.GetFromJsonAsync<JsonElement>(site);
        Assert.Equal("வணக்கம்", page.GetProperty("description").GetString());
        Assert.Equal("Chennai", page.GetProperty("address").GetProperty("city").GetString());
        Assert.Equal("https://wa.me/919000000002", page.GetProperty("whatsAppUrl").GetString());
        Assert.Equal("https://instagram.com/example", page.GetProperty("socialLinks").GetProperty("instagram").GetString());
        Assert.Equal(1, page.GetProperty("workingHours").GetArrayLength());
        Assert.Equal(11, page.GetProperty("galleryUrls").GetArrayLength());
        var logo = page.GetProperty("logoUrl").GetString();
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(logo)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync($"{site}/media/{stored[10]}")).StatusCode);
        // All photos stay visible across legacy subscription changes.
        async Task SelectGalleryPlan(string[] codes)
        {
            var route = $"/api/v1/subscriptions/{id}";
            var previewResponse = await owner.PostAsJsonAsync(route + "/preview", new { codes });
            previewResponse.EnsureSuccessStatusCode();
            var body = await previewResponse.Content.ReadFromJsonAsync<JsonElement>();
            var planToken = body.GetProperty("token").GetString();
            (await owner.PostAsJsonAsync(route + "/confirm", new { codes, token = planToken })).EnsureSuccessStatusCode();
        }
        var hidden = $"{site}/media/{stored[10]}";
        var privatePhoto = $"{path}/media/{stored[10]}";
        var original = await owner.GetByteArrayAsync(privatePhoto);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(privatePhoto)).StatusCode);
        await SelectGalleryPlan(["WEBSITE", "ONLINE_PAYMENT"]);
        Assert.Equal(original, await visitor.GetByteArrayAsync(hidden));
        var expanded = await visitor.GetFromJsonAsync<JsonElement>(site);
        Assert.Equal(11, expanded.GetProperty("galleryUrls").GetArrayLength());
        await SelectGalleryPlan(["WEBSITE"]);
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(hidden)).StatusCode);
        Assert.Equal(original, await owner.GetByteArrayAsync(privatePhoto));

        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"{path}/media/{stored[0]}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"{site}/media/{stored[0]}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync($"{site}/media/{stored[10]}")).StatusCode);
        await CategorySeed.RunAsync(db);
        async Task SwitchCategory(string code)
        {
            var selected = await db.BusinessCategories.SingleAsync(c => c.Code == code);
            (await owner.PutAsJsonAsync(path, data with { categoryId = selected.Id })).EnsureSuccessStatusCode();
        }
        await SwitchCategory("DOCTOR");
        var date = DateTimeOffset.UtcNow.Date.AddDays(2).AddHours(11);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsJsonAsync(path + "/slots", new { date })).StatusCode);
        await SelectGalleryPlan(["WEBSITE", "APPOINTMENT_BOOKING","ONLINE_PAYMENT"]);
        (await owner.PostAsJsonAsync(path + "/slots", new { date })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync(path + "/slots", new { date })).StatusCode);
        var available = await visitor.GetFromJsonAsync<JsonElement>(site + "?includeCatalogue=true");
        var slotId = Assert.Single(available.GetProperty("slots").EnumerateArray()).GetProperty("id").GetGuid();
        var appointment = new { name = "Visitor", phone = "+919000000001", message = "Appointment", slotId };
        await RefreshAsync(visitor);
        (await visitor.PostAsJsonAsync(site + "/enquiries", appointment)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await visitor.PostAsJsonAsync(site + "/enquiries", appointment)).StatusCode);
        await SwitchCategory("BRIDAL");
        var bridalTime = date.AddDays(3);
        (await owner.PostAsJsonAsync(path + "/slots", new { date = bridalTime })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict,(await owner.PostAsJsonAsync(path + "/slots", new { date=bridalTime.AddMinutes(135) })).StatusCode);
        var bridalPage = await visitor.GetFromJsonAsync<JsonElement>(site + "?includeCatalogue=true");
        var bridalId = Assert.Single(bridalPage.GetProperty("slots").EnumerateArray()).GetProperty("id").GetGuid();
        var existingLooks=await owner.GetFromJsonAsync<JsonElement>($"{Business}/{id}/catalogue");
        var lookId=existingLooks.GetProperty("items")[0].GetProperty("id").GetGuid();
        (await owner.PutAsJsonAsync($"{Business}/{id}/catalogue/{lookId}",new {kind="Service",name="Bridal styling",price=12000,isEnabled=true,isAvailable=true})).EnsureSuccessStatusCode();
        var bridal = new { itemId=lookId,name="Demo bride",phone="+919000000001",message="Trial",slotId=bridalId,venue="Chennai",ceremony="Wedding 10am" };
        await RefreshAsync(bridalGuest);
        var response = await bridalGuest.PostAsJsonAsync(site + "/enquiries", bridal);
        response.EnsureSuccessStatusCode();
        var ticket=(await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("ticket").GetString();
        async Task CheckUpdate(string expected){
            var result=await bridalGuest.PostAsJsonAsync("/api/v1/public/bridal-status",new {ticket});
            result.EnsureSuccessStatusCode();
            Assert.Equal(expected,(await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        }
        await CheckUpdate("Requested");
        var bookingPath = path + "/records/" + bridalId;
        Assert.Equal(HttpStatusCode.Conflict,(await owner.PostAsync(bookingPath + "/Completed",null)).StatusCode);
        (await owner.PostAsync(bookingPath + "/Booked",null)).EnsureSuccessStatusCode();
        await CheckUpdate("Booked");
        var receipts = path+"/bridal/"+bridalId+"/receipts";
        var advance = new {amount=3000,expectedPaid=0,online=false};
        Assert.Equal(HttpStatusCode.NotFound,(await other.PostAsJsonAsync(receipts,advance)).StatusCode);
        (await owner.PostAsJsonAsync(receipts,advance)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict,(await owner.PostAsJsonAsync(receipts,advance)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await owner.PostAsJsonAsync(receipts,new {amount=9001,expectedPaid=3000})).StatusCode);
        (await owner.PostAsJsonAsync(receipts,new {amount=9000,expectedPaid=3000})).EnsureSuccessStatusCode();
        var calendar = await owner.GetFromJsonAsync<JsonElement>(path + "/tools");
        Assert.Contains(calendar.GetProperty("bookings").EnumerateArray(), b => b.GetProperty("id").GetGuid()==bridalId && b.GetProperty("paid").GetDecimal()==12000);
        (await owner.PostAsync(bookingPath + "/Completed",null)).EnsureSuccessStatusCode();
        await SwitchCategory("FINANCE");
        (await owner.PostAsJsonAsync(path + "/collections", new { label = "Synthetic invoice", date, amount = 120 })).EnsureSuccessStatusCode();
        var records = await owner.GetFromJsonAsync<JsonElement>(path + "/tools");
        var invoice = records.GetProperty("records").EnumerateArray().Single(r => r.GetProperty("kind").GetString() == "Collection");
        var action = path + "/records/" + invoice.GetProperty("id").GetGuid() + "/Collected";
        (await owner.PostAsync(action, null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync(action, null)).StatusCode);
        (await owner.PutAsJsonAsync(path, data)).EnsureSuccessStatusCode();
        await SelectGalleryPlan(["WEBSITE"]);
        Assert.DoesNotContain(login, page.GetRawText());
        Assert.DoesNotContain(id.ToString(), page.GetRawText());
        Assert.False(page.TryGetProperty("subscription", out _));
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync(path + "/unpublish", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(site)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(site + "/catalogue")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.PostAsJsonAsync(site + "/enquiries",
            new { name = "Guest", phone = "9000000000", message = "Hello" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(logo)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync(path + "/publish", null)).StatusCode);
        var plans = $"/api/v1/subscriptions/{id}";
        var before = await owner.GetFromJsonAsync<JsonElement>(plans);
        var cancel = new { lastChangedAt = before.GetProperty("lastChangedAt").GetDateTimeOffset() };
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync(plans + "/cancel", cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsJsonAsync(plans + "/cancel", cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync(plans + "/cancel", cancel)).StatusCode);
        var stopped = await owner.GetFromJsonAsync<JsonElement>(plans);
        var offline = await visitor.GetFromJsonAsync<JsonElement>(directoryPath);
        Assert.Empty(offline.GetProperty("items").EnumerateArray());
        Assert.Equal("Cancelled", stopped.GetProperty("status").GetString());
        Assert.Equal(0, stopped.GetProperty("enabled").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(site)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(logo)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(site + "/catalogue")).StatusCode);
        var codes = new[] { "WEBSITE" };
        var quote = await owner.PostAsJsonAsync(plans + "/preview", new { codes });
        var token = (await quote.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        (await owner.PostAsJsonAsync(plans + "/confirm", new { codes, token })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync(plans + "/cancel", cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(logo)).StatusCode);
        var restored = await visitor.GetFromJsonAsync<JsonElement>(site);
        Assert.Equal("வணக்கம்", restored.GetProperty("description").GetString());
        await db.Subscriptions.IgnoreQueryFilters().Where(s => s.TenantId == id)
            .ExecuteUpdateAsync(x => x.SetProperty(s => s.Status, SubscriptionStatus.Paused));
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(site)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(site + "/catalogue")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.PostAsJsonAsync(site + "/enquiries",
            new { name = "Guest", phone = "9000000000", message = "Hello" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(logo)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Upload(owner, id)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PutAsJsonAsync(path, data)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync(path + "/unpublish", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsync(path + "/publish", null)).StatusCode);
    }

    [PostgresTests.LocalPostgresFact]
    public async Task SessionsEnforceCsrfAndMembership()
    {
        var cs = Environment.GetEnvironmentVariable("FLEXORA_TEST_CONNECTION")!;
        var root = Directory.CreateTempSubdirectory("flexora-media-");
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(
            host => host.UseSetting("ConnectionStrings:Flexora", cs).UseSetting("Media:Root", root.FullName));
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
        var secondSlug = "second-" + slug;
        var category = new BusinessCategory("Studio", Guid.NewGuid().ToString("N"));
        db.Add(category);
        await db.SaveChangesAsync();
        try
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync(Business)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(Auth + "login", new { email, password = "bad" })).StatusCode);
            await RegisterAndLogin(owner, email);
            var adminPassword = await RegisterAndLogin(other, secondEmail);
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
            using var visitor = factory.CreateClient(options);
            await CheckWebhook(visitor, db, id, factory.Services.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>());
            Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsync($"{Business}/{id}/profile/publish", null)).StatusCode);
            var second = await other.PostAsJsonAsync(Business, new
            {
                name = "Second Bakery", slug = secondSlug, categoryId = category.Id
            });
            Assert.Equal(HttpStatusCode.Created, second.StatusCode);
            var secondId = (await second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            await VerifyTwoOwners(owner, other, id, secondId);
            await VerifySubscriptions(owner, other, id, db);
            const string platform = "/api/v1/platform";
            var suspend = $"{platform}/{id}/suspend";
            Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(platform)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync(platform)).StatusCode);
            var settings = factory.Services.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
            settings["Platform:AdminUserId"] = (await db.Users.SingleAsync(u => u.Email == secondEmail)).Id.ToString();
            Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsync(suspend, null)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await other.GetAsync(platform)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await other.PostAsJsonAsync(Auth + "admin-login", new { email = secondEmail, password = adminPassword })).StatusCode);
            await RefreshAsync(other);
            var summary = await other.GetFromJsonAsync<JsonElement>(platform);
            Assert.True(summary.GetProperty("total").GetInt32() > 0);
            var studio = $"{Business}/{id}/profile";
            var bytes = System.Text.Encoding.UTF8.GetBytes("<h1>Private reference</h1>");
            (await owner.PostAsJsonAsync(studio + "/reference", new {
                notes = "Personal design", file = Convert.ToBase64String(bytes), kind = "html"
            })).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(studio + "/tools")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync(platform + "/references")).StatusCode);
            var reviews = await other.GetFromJsonAsync<JsonElement[]>(platform + "/references");
            var review = reviews!.Single(r => r.GetProperty("id").GetGuid() == id);
            var reviewUrl = $"{platform}/references/{id}/" + review.GetProperty("revision").GetGuid();
            Assert.Equal(bytes, await other.GetByteArrayAsync(reviewUrl));
            var decision = new { layout = "Arch", colour = "#552211" };
            (await other.PostAsJsonAsync(reviewUrl, decision)).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.Conflict, (await other.PostAsJsonAsync(reviewUrl, decision)).StatusCode);
            Assert.Contains("Arch", await owner.GetStringAsync(studio + "/tools"));
            Assert.DoesNotContain("Arch", await other.GetStringAsync($"{Business}/{secondId}/profile/tools"));
            Assert.Equal(HttpStatusCode.NoContent, (await other.PostAsync(suspend, null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync(url)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await other.PostAsync(suspend, null)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await other.PostAsync($"{platform}/{id}/activate", null)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(url)).StatusCode);
            var deactivate = $"{platform}/{id}/deactivate";
            Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsync(deactivate, null)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await other.PostAsync(deactivate, null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync(url)).StatusCode);
            Assert.NotNull(await db.Tenants.IgnoreQueryFilters().Where(t => t.Id == id)
                .Select(t => t.DeactivatedAt).SingleAsync());
            Assert.Equal(HttpStatusCode.Conflict, (await other.PostAsync(deactivate, null)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await other.PostAsync($"{platform}/{id}/activate", null)).StatusCode);
            Assert.Null(await db.Tenants.IgnoreQueryFilters().Where(t => t.Id == id)
                .Select(t => t.DeactivatedAt).SingleAsync());
            Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(url)).StatusCode);
            settings["Platform:AdminUserId"] = null;
            Assert.Equal(HttpStatusCode.Forbidden, (await other.GetAsync(platform)).StatusCode);
            Assert.Equal(12, Directory.GetFiles(Path.Combine(root.FullName, id.ToString("N"))).Length);
            using var guestServer = factory.WithWebHostBuilder(_ => { });
            using var bridalGuest = guestServer.CreateClient(options);
            await VerifyWebsite(bridalGuest, owner, other, visitor, db, id, slug, category.Id, email);
            var attempts = new List<HttpStatusCode>();
            for (int n = 0; n < 11; n++)
                attempts.Add((await visitor.PostAsJsonAsync($"/api/v1/public/{slug}/enquiries",
                    new { name = "Guest", message = "Hello", website = "spam" })).StatusCode);
            Assert.Contains(HttpStatusCode.TooManyRequests, attempts);
            Assert.Equal(4, await db.Enquiries.IgnoreQueryFilters().CountAsync(e => e.TenantId == id));
            Assert.Equal(9, await db.SubscriptionHistories.IgnoreQueryFilters().CountAsync(h => h.TenantId == id));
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
            root.Delete(recursive: true);
            var ids = db.Tenants.IgnoreQueryFilters().Where(t => t.Slug == slug || t.Slug == secondSlug).Select(t => t.Id);
            await db.Enquiries.IgnoreQueryFilters().Where(e => ids.Contains(e.TenantId)).ExecuteDeleteAsync();
            await db.CatalogueItems.IgnoreQueryFilters().Where(i => ids.Contains(i.TenantId)).ExecuteDeleteAsync();
            await db.SubscriptionHistories.IgnoreQueryFilters().Where(h => ids.Contains(h.TenantId)).ExecuteDeleteAsync();
            await db.SubscriptionItems.IgnoreQueryFilters().Where(i => ids.Contains(i.TenantId)).ExecuteDeleteAsync();
            await db.Subscriptions.IgnoreQueryFilters().Where(s => ids.Contains(s.TenantId)).ExecuteDeleteAsync();
            await db.BusinessProfiles.IgnoreQueryFilters().Where(p => ids.Contains(p.TenantId)).ExecuteDeleteAsync();
            await db.TenantMembers.IgnoreQueryFilters().Where(m => ids.Contains(m.TenantId)).ExecuteDeleteAsync();
            await db.Tenants.IgnoreQueryFilters().Where(t => t.Slug == slug || t.Slug == secondSlug).ExecuteDeleteAsync();
            await db.Users.Where(u => u.Email == email || u.Email == secondEmail).ExecuteDeleteAsync();
            await db.BusinessCategories.Where(c => c.Id == category.Id).ExecuteDeleteAsync();
        }
    }
}
