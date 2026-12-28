using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Flexora.API.Controllers;

public sealed partial class ProfileController
{
    public sealed record Brief([Required,MaxLength(1200)]string Notes, [MaxLength(2048)]string? Link, string? File, string? Kind);
    [HttpPost("reference"), RequestSizeLimit(7300000)]
    public async Task<IActionResult> Reference(Guid id, Brief input, CancellationToken ct)
    {
        if(await OwnerProfile(id,ct)==null) return NotFound();
        if(!string.IsNullOrWhiteSpace(input.Link) && (!Uri.TryCreate(input.Link,UriKind.Absolute,out var uri)
            || uri.Scheme!="https" || uri.UserInfo.Length>0)) return BadRequest("Use a public HTTPS reference link.");
        byte[]? data=null;
        if(!string.IsNullOrEmpty(input.File))
        {
            if(input.Kind is not ("html" or "png" or "jpg" or "webp")) return BadRequest();
            try { data=Convert.FromBase64String(input.File); } catch(FormatException){return BadRequest();}
            if(data.Length is 0 or >5242880) return BadRequest();
        }
        if(data==null && string.IsNullOrWhiteSpace(input.Link)) return BadRequest("Provide a link or attachment.");
        // Files are opaque review material. Never serve them as executable web content.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO studio_requests (tenant_id,revision,brief,link,attachment,kind)
            VALUES ({id},{Guid.NewGuid()},{input.Notes},{input.Link},{data},{input.Kind})
            ON CONFLICT (tenant_id) DO UPDATE SET revision=excluded.revision,brief=excluded.brief,
            link=excluded.link,attachment=excluded.attachment,kind=excluded.kind,state='Pending'
            """,ct);
        return NoContent();
    }

    public sealed class Assignment
    {
        public string Layout {get;set;}="";
        public string Colour {get;set;}="";
    }
    private async Task<Assignment?> Assigned(Guid id,CancellationToken ct) =>
        await db.Database.SqlQuery<Assignment>($"""
            SELECT layout AS "Layout",colour AS "Colour" FROM studio_requests
            WHERE tenant_id={id} AND active
            """).SingleOrDefaultAsync(ct);

    public sealed class ToolRecord
    {
        public Guid Id {get;set;}
        public string Kind {get;set;}="";
        public string Label {get;set;}="";
        public DateTimeOffset Due {get;set;}
        public decimal Amount {get;set;}
        public string Status {get;set;}="";
    }
    [HttpGet("tools")]
    public async Task<IActionResult> Tools(Guid id,CancellationToken ct)
    {
        var profile=await OwnerProfile(id,ct);
        if(profile==null)return NotFound();
        var request=await db.Database.SqlQuery<string>($"SELECT state AS \"Value\" FROM studio_requests WHERE tenant_id={id}").SingleOrDefaultAsync(ct);
        var bookings = await db.Database.SqlQuery<Booking>($"""
            SELECT a.id AS "Id",a.due AS "Due",a.label AS "Label",a.status AS "Status",
                a.duration_min AS "Duration",a.buffer_min AS "Buffer",a.amount AS "Total",
                a.contact_phone AS "Phone",a.contact_email AS "Email",
                COALESCE((SELECT sum(p.amount) FROM studio_records p WHERE p.appointment_id=a.id AND p.tenant_id={id} AND p.status='Paid'),0) AS "Paid",
                (SELECT p.checkout FROM studio_records p WHERE p.appointment_id=a.id AND p.tenant_id={id} AND p.status='Pending') AS "Link",
                (SELECT p.id FROM studio_records p WHERE p.appointment_id=a.id AND p.tenant_id={id} AND p.status='Pending') AS "Pending"
            FROM studio_records a WHERE a.tenant_id={id} AND a.kind='Appointment' ORDER BY a.due
            """).ToListAsync(ct);
        var records=await db.Database.SqlQuery<ToolRecord>($"""
            SELECT id AS "Id",kind AS "Kind",label AS "Label",due AS "Due",amount AS "Amount",status AS "Status"
            FROM studio_records WHERE tenant_id={id} ORDER BY due DESC LIMIT 500
            """).ToListAsync(ct);
        return Ok(new {bookings,request,assigned=await Assigned(id,ct),records});
    }

    [HttpPost("private/{active:bool}")]
    public async Task<IActionResult> Choose(Guid id,bool active,CancellationToken ct)
    {
        if(await OwnerProfile(id,ct)==null)return NotFound();
        return await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE studio_requests SET active={active} WHERE tenant_id={id} AND layout IS NOT NULL",ct)==1?NoContent():NotFound();
    }
    public sealed record Due([Required,MaxLength(90)]string Label,DateTimeOffset Date,decimal Amount);
    [HttpPost("collections")]
    public async Task<IActionResult> Collect(Guid id,Due input,CancellationToken ct)
    {
        var p=await OwnerProfile(id,ct);
        if(p?.BusinessCategory.Code!="FINANCE")return NotFound();
        if(input.Amount is <=0 or >999999999 || decimal.Round(input.Amount,2)!=input.Amount || input.Date==default)return BadRequest();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO studio_records(id,tenant_id,kind,label,due,amount,status)
            VALUES({Guid.NewGuid()},{id},'Collection',{input.Label},{input.Date.ToUniversalTime()},{input.Amount},'Due')
            """,ct);
        return NoContent();
    }
    [HttpPost("records/{record:guid}/{state}")]
    public async Task<IActionResult> Transition(Guid id,Guid record,string state,CancellationToken ct)
    {
        if(await OwnerProfile(id,ct)==null)return NotFound();
        var count=await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE studio_records SET status={state} WHERE tenant_id={id} AND id={record} AND
            ((kind='Collection' AND status='Due' AND {state}='Collected') OR
             (kind='Appointment' AND ((status='Requested' AND {state} IN ('Booked','Cancelled')) OR (status='Open' AND {state}='Cancelled') OR
              (status='Booked' AND {state} IN ('Completed','Cancelled')))))
            """,ct);
        return count==1?NoContent():Conflict();
    }

    public sealed record Booking(Guid Id, DateTimeOffset Due, string Label, string Status,
        int Duration,int Buffer,decimal Total,string? Phone,string? Email,decimal Paid,string? Link,Guid? Pending);
    public sealed record Slot(DateTimeOffset Date,int? Duration=null,int? Buffer=null);
    [HttpPost("slots")]
    public async Task<IActionResult> OpenSlot(Guid id,Slot input,CancellationToken ct)
    {
        var p=await OwnerProfile(id,ct);
        if(p==null || p.BusinessCategory.Code is not ("BRIDAL" or "DOCTOR" or "THERAPY" or "PHYSIO"))return NotFound();
        var plan = await access.MediaPlanAsync(p.Tenant,ct);
        if(!plan.Enabled || (!plan.Booking && p.BusinessCategory.Code!="BRIDAL"))return Forbid();
        var date=input.Date.ToUniversalTime();
        if(date<DateTimeOffset.UtcNow || date>DateTimeOffset.UtcNow.AddYears(1) || date.Ticks%TimeSpan.TicksPerMinute!=0)return BadRequest();
        var duration=input.Duration??120;
        var buffer=input.Buffer??30;
        if(duration is <15 or >720 || buffer is <0 or >360) return BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        if(p.BusinessCategory.Code=="BRIDAL"){
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({id.ToString()},0))",ct);
            var until=date.AddMinutes(duration+buffer);
            if(await db.Database.SqlQuery<int>($"""
                SELECT 1 AS "Value" FROM studio_records WHERE tenant_id={id} AND kind='Appointment' AND status<>'Cancelled'
                    AND due<{until} AND due+(duration_min+buffer_min)*interval '1 minute'>{date}
                """).AnyAsync(ct))return Conflict(new {error="Overlaps an existing slot or its travel buffer."});
        }
        var count=await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO studio_records(id,tenant_id,kind,label,due,status,duration_min,buffer_min)
            VALUES({Guid.NewGuid()},{id},'Appointment','Available',{date},'Open',{duration},{buffer}) ON CONFLICT DO NOTHING
            """,ct);
        await tx.CommitAsync(ct);
        return count==1?NoContent():Conflict(new {error="This time already exists."});
    }

    private Task<List<ToolRecord>> Slots(Guid id,CancellationToken ct) =>
        db.Database.SqlQuery<ToolRecord>($"""
            SELECT id AS "Id",kind AS "Kind",label AS "Label",due AS "Due",amount AS "Amount",status AS "Status"
            FROM studio_records WHERE tenant_id={id} AND kind='Appointment' AND status='Open' AND due>now()
            ORDER BY due LIMIT 60
            """).ToListAsync(ct);
}
