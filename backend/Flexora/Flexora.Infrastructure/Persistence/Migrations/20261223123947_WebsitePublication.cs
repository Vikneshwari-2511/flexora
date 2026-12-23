using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Flexora.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WebsitePublication : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_published",
                table: "business_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_published",
                table: "business_profiles");
        }
    }
}
