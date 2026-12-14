using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Api.Utility
{
    // Enregistrement refusé par la base de données : au lieu d'une erreur 500 sans explication
    // (« Erreur lors de l'enregistrement »), l'écran reçoit la raison en clair — en particulier le
    // champ trop long (ex. un téléphone suivi de « numéro du mari, appeler le soir »).
    public class DbErrorFilter : IExceptionFilter
    {
        private readonly ILogger<DbErrorFilter> _logger;

        public DbErrorFilter(ILogger<DbErrorFilter> logger)
        {
            _logger = logger;
        }

        // Nom des champs tel qu'il apparaît à l'écran.
        private static readonly Dictionary<string, string> Libelles = new()
        {
            ["Telephone"] = "Téléphone",
            ["PhoneNumber"] = "Téléphone",
            ["Email"] = "E-mail",
            ["Nom"] = "Nom",
            ["LastName"] = "Nom",
            ["Prenom"] = "Prénom",
            ["Firstname"] = "Prénom",
            ["Origine"] = "Pays d'origine",
            ["Civilite"] = "Civilité",
            ["Mandant"] = "Mandant",
            ["Statut"] = "Statut",
            ["MesureVisee"] = "Mesure visée",
            ["TransmissionAS"] = "Transmission à l'AS",
            ["EquipementInformatique"] = "Équipement informatique",
            ["Organisme"] = "Organisme",
            ["Motif"] = "Motif",
        };

        public void OnException(ExceptionContext context)
        {
            if (context.Exception is not DbUpdateException ex) return;

            _logger.LogWarning(ex, "Enregistrement refusé par la base de données");
            var (status, message) = Traduire(ex);
            context.Result = new ObjectResult(message) { StatusCode = status };
            context.ExceptionHandled = true;
        }

        private static (int Status, string Message) Traduire(DbUpdateException ex)
        {
            if (ex is DbUpdateConcurrencyException)
                return (409, "Cette fiche a été modifiée ou supprimée entre-temps : rechargez la page puis recommencez.");

            var tropLongs = ChampsTropLongs(ex).ToList();
            if (tropLongs.Count > 0) return (400, string.Join(" ", tropLongs));

            return (ex.InnerException as PostgresException)?.SqlState switch
            {
                "22001" => (400, "Un des textes saisis est trop long : raccourcissez-le puis enregistrez à nouveau."),
                "23505" => (409, "Cet élément existe déjà (doublon) : vérifiez qu'il n'a pas déjà été saisi."),
                "23503" => (409, "Cet enregistrement fait référence à un élément qui n'existe plus (ou qui est encore utilisé ailleurs) : rechargez la page."),
                "23502" => (400, "Un champ obligatoire est vide."),
                _ => (500, "La base de données a refusé l'enregistrement. Réessayez ; si le problème continue, signalez-le avec l'heure et la fiche concernée."),
            };
        }

        // Champs dont le texte dépasse la longueur autorisée par la base (d'après le modèle EF).
        private static IEnumerable<string> ChampsTropLongs(DbUpdateException ex)
        {
            foreach (var entry in ex.Entries)
            {
                foreach (var prop in entry.Properties)
                {
                    var max = prop.Metadata.GetMaxLength();
                    if (max == null || prop.CurrentValue is not string valeur || valeur.Length <= max) continue;

                    var nom = prop.Metadata.Name;
                    var libelle = Libelles.TryGetValue(nom, out var l) ? l : nom;
                    var conseil = nom is "Telephone" or "PhoneNumber"
                        ? " Gardez seulement le numéro et une courte précision (ex. « 079 123 45 67 (mari) ») ; une remarque plus longue va dans les remarques."
                        : " Raccourcissez-le.";
                    yield return $"« {libelle} » est trop long : {valeur.Length} caractères, {max} au maximum.{conseil}";
                }
            }
        }
    }
}
