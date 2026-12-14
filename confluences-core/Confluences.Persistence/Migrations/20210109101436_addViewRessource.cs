using Microsoft.EntityFrameworkCore.Migrations;
using System.IO;
using System.Runtime.CompilerServices;

namespace IdentityServerAspNetIdentity.Migrations
{
    public partial class addViewRessource : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Le SQL de la vue est dans Migrations/SQL/RessourceView.sql, à côté de ce fichier.
            // Son chemin est retrouvé depuis l'emplacement de ce fichier source (et non plus un
            // chemin Windows écrit en dur) : le script fonctionne sur n'importe quel poste, y
            // compris dans le conteneur Docker qui génère migration.sql.
            var sqlFile = Path.Combine(DossierDeCeFichier(), "SQL", "RessourceView.sql");

            if (File.Exists(sqlFile))
            {
                migrationBuilder.Sql(File.ReadAllText(sqlFile).TrimStart('﻿'));
            }
            else
            {
                // Vieille migration (2021) : on avertit sans faire échouer tout le processus.
                System.Console.WriteLine($"ATTENTION : le fichier SQL n'a pas été trouvé ici : {sqlFile}. Migration ignorée.");
            }
        }

        private static string DossierDeCeFichier([CallerFilePath] string chemin = "") => Path.GetDirectoryName(chemin) ?? "";

        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
