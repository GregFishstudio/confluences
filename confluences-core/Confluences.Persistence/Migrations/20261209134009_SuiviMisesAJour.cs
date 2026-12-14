using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityServerAspNetIdentity.Migrations
{
    public partial class SuiviMisesAJour : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Stages",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedByName",
                table: "Stages",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedByName",
                table: "Marrainages",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Entreprises",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedByName",
                table: "Entreprises",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedByName",
                table: "Candidatures",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "IdentiteUpdatedAt",
                table: "AspNetUsers",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentiteUpdatedByName",
                table: "AspNetUsers",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Stages");

            migrationBuilder.DropColumn(
                name: "UpdatedByName",
                table: "Stages");

            migrationBuilder.DropColumn(
                name: "UpdatedByName",
                table: "Marrainages");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Entreprises");

            migrationBuilder.DropColumn(
                name: "UpdatedByName",
                table: "Entreprises");

            migrationBuilder.DropColumn(
                name: "UpdatedByName",
                table: "Candidatures");

            migrationBuilder.DropColumn(
                name: "IdentiteUpdatedAt",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "IdentiteUpdatedByName",
                table: "AspNetUsers");
        }
    }
}
