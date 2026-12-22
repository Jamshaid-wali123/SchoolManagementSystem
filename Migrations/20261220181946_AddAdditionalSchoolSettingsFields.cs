using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddAdditionalSchoolSettingsFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAtUtc",
                table: "SchoolSettings",
                type: "datetime(6)",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP(6)");

            migrationBuilder.AddColumn<string>(
                name: "LogoUrl",
                table: "SchoolSettings",
                type: "longtext",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrimaryColor",
                table: "SchoolSettings",
                type: "longtext",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SecondaryColor",
                table: "SchoolSettings",
                type: "longtext",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAtUtc",
                table: "SchoolSettings",
                type: "datetime(6)",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP(6)");

            migrationBuilder.AddColumn<string>(
                name: "Website",
                table: "SchoolSettings",
                type: "longtext",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedAtUtc",
                table: "SchoolSettings");

            migrationBuilder.DropColumn(
                name: "LogoUrl",
                table: "SchoolSettings");

            migrationBuilder.DropColumn(
                name: "PrimaryColor",
                table: "SchoolSettings");

            migrationBuilder.DropColumn(
                name: "SecondaryColor",
                table: "SchoolSettings");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "SchoolSettings");

            migrationBuilder.DropColumn(
                name: "Website",
                table: "SchoolSettings");
        }
    }
}
