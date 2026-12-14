using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Confluences.Domain.Entities;
using Confluences.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Api.Utility
{
    // Plateforme d'enseignement : session à afficher pour une classe ou une personne.
    // Les groupes de la session suivante sont constitués à l'avance (reconductions, candidatures
    // « Inscrit-e ») : une session pas encore commencée ne doit pas remplacer celle en cours.
    public class SessionEnCours
    {
        // Début réel par (type, année, numéro), d'après le calendrier de formation.
        private readonly Dictionary<(string Type, int Annee, int Numero), DateTime> _debuts = new();

        private SessionEnCours() { }

        public static async Task<SessionEnCours> ChargerAsync(ConfluencesDbContext db)
        {
            var r = new SessionEnCours();
            var calendrier = await db.SessionFormations.AsNoTracking()
                .Select(f => new { f.Type, f.StartDate }).ToListAsync();
            foreach (var g in calendrier.GroupBy(f => (Type: f.Type.ToLower(), f.StartDate.Year)))
            {
                int n = 0;
                foreach (var f in g.OrderBy(f => f.StartDate)) r._debuts[(g.Key.Type, g.Key.Year, ++n)] = f.StartDate.Date;
            }
            return r;
        }

        // DateStart ne suffit pas : par convention c'est le 1er du mois N (session N), pas la vraie
        // date. Sans calendrier pour l'année, on prend le début du trimestre N.
        public bool AVenir(DateTime dateStart, int numero, string? classe, DateTime aujourdhui)
        {
            int annee = dateStart.Year;
            if (annee < aujourdhui.Year) return false;
            var nom = (classe ?? "").ToLowerInvariant();
            var type = nom.Contains("tele") || nom.Contains("télé") ? "telecours" : nom.Contains("a2") ? "fi_a2" : "fi_a1";
            if (!_debuts.TryGetValue((type, annee, numero), out var debut))
                debut = numero >= 1 && numero <= 4 ? new DateTime(annee, (numero - 1) * 3 + 1, 1) : dateStart.Date;
            return debut > aujourdhui.Date;
        }

        // Session d'une candidature parmi ses sessions visées ("2026-4", "2027-1"…) : la première pas
        // encore commencée (une personne inscrite en décembre pour « S4 2026, S1 2027 » arrive en
        // S1 2027). Si toutes ont commencé : la dernière (arrivée en cours de session).
        public (int Annee, int Numero)? SessionVisee(IEnumerable<string> cles, string? classe)
        {
            var jour = DateTime.Today;
            var liste = cles.Select(k => k.Split('-'))
                .Where(b => b.Length == 2 && int.TryParse(b[0], out _) && int.TryParse(b[1], out _))
                .Select(b => (Annee: int.Parse(b[0]), Numero: int.Parse(b[1])))
                .Where(x => x.Numero >= 1 && x.Numero <= 4)
                .Distinct().OrderBy(x => x.Annee).ThenBy(x => x.Numero).ToList();
            if (liste.Count == 0) return null;
            foreach (var x in liste)
                if (AVenir(new DateTime(x.Annee, x.Numero, 1), x.Numero, classe, jour)) return x;
            return liste[^1];
        }

        // La plus récente des sessions commencées ; si aucune ne l'est encore, la première à venir.
        public Session? Choisir(IEnumerable<Session> sessions, string? classe = null)
        {
            var jour = DateTime.Today;
            var liste = sessions.OrderByDescending(s => s.DateStart).ToList();
            return liste.FirstOrDefault(s => !AVenir(s.DateStart, s.SessionNumberId, classe ?? s.SchoolClassRoom?.SchoolClassRoomName, jour))
                ?? liste.LastOrDefault();
        }
    }
}
