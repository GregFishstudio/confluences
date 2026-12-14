using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Api.Documents
{
    // Règles de rédaction des bilans de mesure (demande de décembre 2026).
    //  - Nettoyage : lignes vides et espaces superflus (souvent laissés par un copier-coller)
    //    retirés, pour ne pas occuper de place dans le PDF entre le texte et la ligne séparatrice.
    //    S'applique à tous les bilans.
    //  - Longueur : à partir de la session 1 de 2027 seulement, chaque rubrique a un nombre de
    //    caractères maximal, pour que la partie rédactionnelle tienne sur une page A4 (le relevé de
    //    présence est en page 2). Mêmes valeurs côté frontend (utils/bilanRegles.js).
    public static class BilanRegles
    {
        public const int AnneeLimites = 2027;

        // Clé = champ du bilan ; valeur = (rubrique affichée, caractères maximum).
        // Repère : une ligne du PDF ≈ 105 caractères. Cours de français et insertion raccourcis
        // par rapport au bilan le plus long de 2026 (≈ 11 et 7 lignes), perspectives allongées.
        public static readonly Dictionary<string, (string Rubrique, int Max)> LimitesFi = new()
        {
            ["EvaluationText"]             = ("Cours de français", 840),
            ["SocialInsertionText"]        = ("Insertion socio-professionnelle", 530),
            ["DigitalSkillsText"]          = ("Utilisation de l'informatique", 320),
            ["IndividualAccompanyingText"] = ("Accompagnement individualisé (notes)", 210),
            ["FollowUpActions"]            = ("Perspectives et objectifs", 420),
        };

        public static readonly Dictionary<string, (string Rubrique, int Max)> LimitesTelecours = new()
        {
            ["EvaluationText"]  = ("Cours de français", 840),
            ["HomeVisitsText"]  = ("Visites à domicile", 530),
            ["FollowUpActions"] = ("Insertion sociale", 530),
            ["ObjectivesText"]  = ("Objectifs", 420),
        };

        public static bool LimitesActives(int annee) => annee >= AnneeLimites;

        // Supprime les espaces en début et en fin de ligne, les lignes vides et les espaces / retours à la
        // ligne en début et en fin de texte. Les retours à la ligne entre paragraphes restent.
        public static string? Nettoyer(string? texte)
        {
            if (texte == null) return null;
            var lignes = texte.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')
                .Select(l => Regex.Replace(l.Replace('\u00A0', ' ').Replace('\t', ' '), " {2,}", " ").Trim())
                .Where(l => l.Length > 0);
            var resultat = string.Join("\n", lignes).Trim();
            return resultat.Length == 0 ? null : resultat;
        }

        // Messages d'erreur pour les rubriques trop longues (vide = tout va bien).
        public static List<string> Depassements(int annee, bool telecours, IReadOnlyDictionary<string, string?> champs)
        {
            var erreurs = new List<string>();
            if (!LimitesActives(annee)) return erreurs;
            foreach (var (champ, (rubrique, max)) in telecours ? LimitesTelecours : LimitesFi)
            {
                var n = champs.TryGetValue(champ, out var t) ? (t ?? "").Length : 0;
                if (n > max) erreurs.Add($"« {rubrique} » : {n} caractères, {max} au maximum.");
            }
            return erreurs;
        }
    }
}
