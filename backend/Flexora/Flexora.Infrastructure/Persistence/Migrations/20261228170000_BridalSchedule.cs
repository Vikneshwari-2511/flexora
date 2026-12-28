using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Flexora.Infrastructure.Persistence.Migrations;

[DbContext(typeof(FlexoraDbContext)), Migration("20261228170000_BridalSchedule")]
public sealed class BridalSchedule : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        ALTER TABLE studio_records
            ADD duration_min integer NOT NULL DEFAULT 120,
            ADD buffer_min integer NOT NULL DEFAULT 30,
            ADD contact_phone text,
            ADD contact_email text,
            ADD appointment_id uuid REFERENCES studio_records(id) ON DELETE CASCADE,
            ADD checkout text;
        CREATE INDEX booking_payments ON studio_records(tenant_id,appointment_id);
        CREATE UNIQUE INDEX single_pending ON studio_records(appointment_id)
            WHERE status='Pending' AND appointment_id IS NOT NULL;
        """);
    protected override void Down(MigrationBuilder m) => m.Sql("""
        ALTER TABLE studio_records DROP COLUMN checkout, DROP COLUMN appointment_id,
            DROP COLUMN contact_email, DROP COLUMN contact_phone, DROP COLUMN buffer_min, DROP COLUMN duration_min;
        """);
}