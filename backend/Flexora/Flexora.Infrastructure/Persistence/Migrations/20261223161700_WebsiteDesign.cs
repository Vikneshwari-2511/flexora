using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Flexora.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WebsiteDesign : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "banner_id",
                table: "business_profiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "brand_color",
                table: "business_profiles",
                type: "character varying(7)",
                maxLength: 7,
                nullable: false,
                defaultValue: "#006958");

            migrationBuilder.AddColumn<string>(
                name: "heading_font",
                table: "business_profiles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Modern");

            migrationBuilder.AddColumn<string>(
                name: "headline",
                table: "business_profiles",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tamil_description",
                table: "business_profiles",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tamil_headline",
                table: "business_profiles",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "template",
                table: "business_profiles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Classic");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "banner_id",
                table: "business_profiles");

            migrationBuilder.DropColumn(
                name: "brand_color",
                table: "business_profiles");

            migrationBuilder.DropColumn(
                name: "heading_font",
                table: "business_profiles");

            migrationBuilder.DropColumn(
                name: "headline",
                table: "business_profiles");

            migrationBuilder.DropColumn(
                name: "tamil_description",
                table: "business_profiles");

            migrationBuilder.DropColumn(
                name: "tamil_headline",
                table: "business_profiles");

            migrationBuilder.DropColumn(
                name: "template",
                table: "business_profiles");
        }
    }
}
