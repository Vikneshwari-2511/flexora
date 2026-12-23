using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Flexora.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProfileAddressValueObject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "address_present",
                table: "business_profiles",
                type: "boolean",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE business_profiles SET address_present = TRUE
                WHERE COALESCE(address_line, city, state, country, postal_code) IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "address_present",
                table: "business_profiles");
        }
    }
}
