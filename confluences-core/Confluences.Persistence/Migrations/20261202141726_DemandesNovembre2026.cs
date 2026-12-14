using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace IdentityServerAspNetIdentity.Migrations
{
    public partial class DemandesNovembre2026 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Nom",
                table: "Stages",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30);

            migrationBuilder.AddColumn<bool>(
                name: "AttestationRecue",
                table: "Stages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "DefraiementPrecisions",
                table: "Stages",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DefraiementRequis",
                table: "Stages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "RapportRecu",
                table: "Stages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<List<string>>(
                name: "SessionsKeys",
                table: "Stages",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            // Expériences existantes : la session principale devient la première session couverte.
            migrationBuilder.Sql(@"
UPDATE ""Stages"" st
SET ""SessionsKeys"" = ARRAY[EXTRACT(YEAR FROM se.""DateStart"")::int::text || '-' || se.""SessionNumberId""::text]
FROM ""Sessions"" se
WHERE st.""SessionId"" = se.""SessionId"";");

            migrationBuilder.AddColumn<string>(
                name: "Categorie",
                table: "StageFiles",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DateRelance",
                table: "Marrainages",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ConventionFilleulSignee",
                table: "MarrainageParticipants",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DateAnnonceAS",
                table: "MarrainageParticipants",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RuptureInitiative",
                table: "MarrainageParticipants",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StatutAnnonceAS",
                table: "MarrainageParticipants",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ContratRemis",
                table: "Candidatures",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ContratSigne",
                table: "Candidatures",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "EquipementInformatique",
                table: "Candidatures",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CvMisAJourLe",
                table: "AspNetUsers",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CvRemarques",
                table: "AspNetUsers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NiveauInitial",
                table: "AspNetUsers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AccompagnementRaisons",
                columns: table => new
                {
                    AccompagnementRaisonId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Annee = table.Column<int>(type: "integer", nullable: false),
                    SessionNumber = table.Column<int>(type: "integer", nullable: false),
                    Raison = table.Column<string>(type: "text", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    UpdatedByName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccompagnementRaisons", x => x.AccompagnementRaisonId);
                    table.ForeignKey(
                        name: "FK_AccompagnementRaisons_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccompagnementRaisons_UserId",
                table: "AccompagnementRaisons",
                column: "UserId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccompagnementRaisons");

            migrationBuilder.DropColumn(
                name: "AttestationRecue",
                table: "Stages");

            migrationBuilder.DropColumn(
                name: "DefraiementPrecisions",
                table: "Stages");

            migrationBuilder.DropColumn(
                name: "DefraiementRequis",
                table: "Stages");

            migrationBuilder.DropColumn(
                name: "RapportRecu",
                table: "Stages");

            migrationBuilder.DropColumn(
                name: "SessionsKeys",
                table: "Stages");

            migrationBuilder.DropColumn(
                name: "Categorie",
                table: "StageFiles");

            migrationBuilder.DropColumn(
                name: "DateRelance",
                table: "Marrainages");

            migrationBuilder.DropColumn(
                name: "ConventionFilleulSignee",
                table: "MarrainageParticipants");

            migrationBuilder.DropColumn(
                name: "DateAnnonceAS",
                table: "MarrainageParticipants");

            migrationBuilder.DropColumn(
                name: "RuptureInitiative",
                table: "MarrainageParticipants");

            migrationBuilder.DropColumn(
                name: "StatutAnnonceAS",
                table: "MarrainageParticipants");

            migrationBuilder.DropColumn(
                name: "ContratRemis",
                table: "Candidatures");

            migrationBuilder.DropColumn(
                name: "ContratSigne",
                table: "Candidatures");

            migrationBuilder.DropColumn(
                name: "EquipementInformatique",
                table: "Candidatures");

            migrationBuilder.DropColumn(
                name: "CvMisAJourLe",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "CvRemarques",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "NiveauInitial",
                table: "AspNetUsers");

            migrationBuilder.AlterColumn<string>(
                name: "Nom",
                table: "Stages",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(60)",
                oldMaxLength: 60,
                oldNullable: true);
        }
    }
}
