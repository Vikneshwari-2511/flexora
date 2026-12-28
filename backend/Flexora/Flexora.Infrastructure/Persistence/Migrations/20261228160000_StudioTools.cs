using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Flexora.Infrastructure.Persistence.Migrations;

[DbContext(typeof(FlexoraDbContext)), Migration("20261228160000_StudioTools")]
public sealed class StudioTools : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE studio_requests(
          tenant_id uuid PRIMARY KEY REFERENCES tenants(id) ON DELETE CASCADE,
          revision uuid NOT NULL, brief text NOT NULL, link text, attachment bytea, kind text,
          state text NOT NULL DEFAULT 'Pending', layout text, colour text, active boolean NOT NULL DEFAULT false);
        CREATE TABLE studio_records(
          id uuid PRIMARY KEY, tenant_id uuid NOT NULL REFERENCES tenants(id) ON DELETE CASCADE,
          kind text NOT NULL, label text NOT NULL, due timestamptz NOT NULL, amount numeric(14,2) NOT NULL DEFAULT 0,
          status text NOT NULL, provider text);
        CREATE INDEX records_by_tenant ON studio_records (tenant_id,kind,due);
        CREATE UNIQUE INDEX one_booking_per_slot ON studio_records (tenant_id,due)
          WHERE kind='Appointment' AND status <> 'Cancelled';
        """);
    protected override void Down(MigrationBuilder m) => m.Sql("DROP TABLE studio_records, studio_requests;");
}
