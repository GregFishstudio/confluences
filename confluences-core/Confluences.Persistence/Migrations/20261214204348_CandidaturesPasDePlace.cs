using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityServerAspNetIdentity.Migrations
{
    public partial class CandidaturesPasDePlace : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AsInformePasDePlaceLe",
                table: "Candidatures",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AsInformePasDePlacePar",
                table: "Candidatures",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RemarquesAdministratives",
                table: "Candidatures",
                type: "text",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AsInformePasDePlaceLe",
                table: "Candidatures");

            migrationBuilder.DropColumn(
                name: "AsInformePasDePlacePar",
                table: "Candidatures");

            migrationBuilder.DropColumn(
                name: "RemarquesAdministratives",
                table: "Candidatures");
        }
    }
}
