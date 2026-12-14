using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Confluences.Persistence;
using Confluences.Domain.Entities;
using Api.Utility;

namespace Api.Controllers
{
    // Inscription d'une personne dans une session (année + numéro + classe), partagée par la page
    // Inscriptions, la fiche de présence (reconduction pour la session suivante) et les
    // candidatures (passage au statut « Inscrit-e »). N'enregistre rien d'autre que l'inscription :
    // les groupes et fiches de présence des autres sessions ne sont pas touchés.
    public class InscriptionCore
    {
        public const string StatutInscrit = "Inscrit-e";

        private readonly ConfluencesDbContext _context;
        private readonly string? _auteurId;

        public InscriptionCore(ConfluencesDbContext context, string? auteurId)
        {
            _context = context;
            _auteurId = auteurId;
        }

        // Nom de l'auteur·e pour « Mis à jour le … par … » des candidatures touchées.
        private string? _auteurNom;
        private async Task<string?> AuteurNom()
        {
            if (_auteurNom != null || string.IsNullOrEmpty(_auteurId)) return _auteurNom;
            var u = await _context.Users.FindAsync(_auteurId);
            _auteurNom = u == null ? null : $"{u.Firstname} {u.LastName}".Trim();
            return _auteurNom;
        }

        public record Resultat(int SessionId, string StudentId, string? Nom, string? Prenom, bool FicheCreee, bool SessionCreee, bool DejaInscrit);

        // Classe d'après son nom (« F&I A1 », « Télécours A1 »…), classes archivées exclues.
        public async Task<int?> ClasseParNom(string nom)
        {
            var classes = await _context.SchoolClassRooms.AsNoTracking().Where(c => !c.IsArchived).ToListAsync();
            var exacte = classes.FirstOrDefault(c => c.SchoolClassRoomName == nom);
            if (exacte != null) return exacte.SchoolClassRoomId;
            var tele = nom.StartsWith("Télé");
            var niveau = nom.Substring(nom.Length - 2);
            return classes.FirstOrDefault(c =>
                (tele ? System.Text.RegularExpressions.Regex.IsMatch(c.SchoolClassRoomName ?? "", "t[ée]l[ée]cours", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
                      : !System.Text.RegularExpressions.Regex.IsMatch(c.SchoolClassRoomName ?? "", "t[ée]l[ée]", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                && (c.SchoolClassRoomName ?? "").Contains(niveau))?.SchoolClassRoomId;
        }

        // Candidature « Inscrit-e » : inscription dans le groupe de sa session visée (la première en
        // cours ou à venir). Le niveau (A1 / A2) se lit dans le statut de liste d'attente d'avant
        // « Inscrit-e » (`statutAvant`, sinon l'historique). Renvoie (fait ?, message à afficher).
        private SessionEnCours? _calendrier;

        // Session dans laquelle une candidature « Inscrit-e » doit être inscrite (null si inconnue).
        public async Task<(int Annee, int Numero)?> SessionDeLaCandidature(Candidature c)
        {
            var nomClasse = await ClasseDeLaCandidature(c, null);
            _calendrier ??= await SessionEnCours.ChargerAsync(_context);
            return _calendrier.SessionVisee(c.SessionsVisees, nomClasse);
        }

        // Classe d'arrivée d'une candidature (null si la mesure est inconnue).
        private async Task<string?> ClasseDeLaCandidature(Candidature c, string? statutAvant)
        {
            statutAvant ??= await _context.CandidatureStatutChanges
                .Where(h => h.CandidatureId == c.CandidatureId && h.Statut == StatutInscrit)
                .OrderByDescending(h => h.ChangedAt).Select(h => h.AncienStatut).FirstOrDefaultAsync();
            return InscriptionsController.GroupeCandidature(c.MesureVisee, statutAvant) switch
            {
                "fi_a1" => "F&I A1",
                "fi_a2" => "F&I A2",
                "telecours" => System.Text.RegularExpressions.Regex.IsMatch(statutAvant ?? "", "A2") ? "Télécours A2" : "Télécours A1",
                _ => null,
            };
        }

        public async Task<(bool Ok, string Message)> InscrireCandidature(Candidature c, string? statutAvant)
        {
            var nomClasse = await ClasseDeLaCandidature(c, statutAvant);
            _calendrier ??= await SessionEnCours.ChargerAsync(_context);
            var visee = _calendrier.SessionVisee(c.SessionsVisees, nomClasse);
            if (visee == null)
                return (false, "Aucune session visée : la personne n'a pas pu être ajoutée à une liste de présence. Indiquez la session visée puis enregistrez à nouveau.");
            var (annee, numero) = visee.Value;
            var session = $"S{numero} {annee}";
            if (nomClasse == null)
                return (false, $"Mesure visée inconnue : la personne n'a pas été ajoutée à la liste de présence de {session}. Indiquez la mesure visée puis enregistrez à nouveau.");
            var classe = await ClasseParNom(nomClasse);
            if (classe == null)
                return (false, $"Classe « {nomClasse} » introuvable : la personne n'a pas été ajoutée à la liste de présence.");
            var (r, erreur) = await InscrireUn(annee, numero, c.ParticipantId, classe.Value, c.CandidatureId);
            if (erreur != null)
                return (false, $"Pas encore sur la liste de présence de {session} : {erreur}");
            return (true, r!.DejaInscrit ? $"Déjà sur la liste de présence {nomClasse} de {session}." : $"Ajouté·e à la liste de présence {nomClasse} de {session}.");
        }

        // Renvoie (résultat, erreur) ; une erreur n'a rien enregistré pour cette personne.
        public async Task<(Resultat? Res, string? Erreur)> InscrireUn(int year, int number, string? studentId, int classeId, int? candidatureId)
        {
            if (number < 1 || number > 4) return (null, "Numéro de session invalide.");
            bool ficheCreee = false, sessionCreee = false;

            // Nouveau·elle candidat·e sans fiche participant·e : la fiche est créée (ou une fiche
            // existante liée) à partir de la candidature, pour pouvoir l'inscrire directement.
            if (string.IsNullOrEmpty(studentId) && candidatureId.HasValue)
            {
                var (id, creee, erreur) = await FicheDepuisCandidature(candidatureId.Value);
                if (erreur != null) return (null, erreur);
                studentId = id!;
                ficheCreee = creee;
            }
            if (string.IsNullOrEmpty(studentId)) return (null, "Participant·e introuvable.");
            var user = await _context.Users.FindAsync(studentId);
            if (user == null) return (null, "Participant·e introuvable.");
            if (!await _context.SchoolClassRooms.AnyAsync(c => c.SchoolClassRoomId == classeId))
                return (null, "Classe introuvable.");

            // Déjà inscrit·e dans cette session (quelle que soit la classe) : on ne double pas.
            var existant = await _context.SessionStudents
                .Where(ss => ss.StudentId == studentId && ss.Session!.SessionNumberId == number && ss.Session.DateStart.Year == year)
                .Select(ss => (int?)ss.SessionId).FirstOrDefaultAsync();
            if (existant.HasValue) return (new Resultat(existant.Value, studentId, user.LastName, user.Firstname, ficheCreee, false, true), null);

            var session = await _context.Sessions.FirstOrDefaultAsync(s =>
                s.SessionNumberId == number && s.DateStart.Year == year && s.SchoolClassRoomId == classeId);
            if (session == null)
            {
                // Même convention que les sessions existantes : début le 1er du mois N de l'année,
                // fin un mois plus tard — seuls l'année, le numéro et la classe comptent pour la fiche
                // de présence, Accomp. & Ateliers et Bilans (les vraies dates viennent du calendrier).
                var start = new DateTime(year, number, 1);
                session = new Session { DateStart = start, DateEnd = start.AddMonths(1), SessionNumberId = number, SchoolClassRoomId = classeId };
                _context.Sessions.Add(session);
                await _context.SaveChangesAsync();
                sessionCreee = true;
            }

            // Statut de départ : d'après le nombre de sessions déjà suivies.
            var dejaSuivies = (await _context.SessionStudents
                    .Where(ss => ss.StudentId == studentId)
                    .Select(ss => new { ss.Session!.DateStart.Year, ss.Session.SessionNumberId })
                    .ToListAsync())
                .Where(x => x.Year < year || (x.Year == year && x.SessionNumberId < number))
                .Distinct()
                .Count();

            _context.SessionStudents.Add(new SessionStudent
            {
                SessionId = session.SessionId,
                StudentId = studentId,
                StatutBeneficiaire = dejaSuivies > 0 ? $"Renouvelé-e {dejaSuivies}" : "Nouveau-elle",
            });

            // Session courante affichée sur la fiche participant (si plus récente).
            if (user.CurrentSessionYear == null || year > user.CurrentSessionYear
                || (year == user.CurrentSessionYear && number > (user.CurrentSessionNumber ?? 0)))
            {
                user.CurrentSessionYear = year;
                user.CurrentSessionNumber = number;
            }

            if (candidatureId.HasValue)
            {
                var candidature = await _context.Candidatures.FindAsync(candidatureId.Value);
                if (candidature != null)
                {
                    if (candidature.Statut != StatutInscrit)
                    {
                        // Changement de statut daté et signé, comme depuis le formulaire.
                        _context.CandidatureStatutChanges.Add(new CandidatureStatutChange
                        {
                            CandidatureId = candidature.CandidatureId,
                            AncienStatut = candidature.Statut,
                            Statut = StatutInscrit,
                            ChangedAt = DateTime.UtcNow,
                            ChangedByUserId = _auteurId,
                        });
                    }
                    candidature.Statut = StatutInscrit;
                    candidature.InscriptionConfirmee = true;
                    if (candidature.ContratMaori) user.ContratMaori = true;
                    candidature.ParticipantId = studentId;
                    candidature.UpdatedAt = DateTime.UtcNow;
                    candidature.UpdatedByName = await AuteurNom();
                }
            }

            await _context.SaveChangesAsync();
            return (new Resultat(session.SessionId, studentId, user.LastName, user.Firstname, ficheCreee, sessionCreee, false), null);
        }

        // Fiche participant·e d'une candidature : celle déjà liée ; sinon une fiche existante au même
        // nom et à la même date de naissance (évite les doublons) ; sinon une nouvelle fiche reprenant
        // les données de la candidature. Renvoie (id, créée ?, erreur).
        public async Task<(string? Id, bool Creee, string? Erreur)> FicheDepuisCandidature(int candidatureId)
        {
            var c = await _context.Candidatures.Include(x => x.AssistantSocial)
                .FirstOrDefaultAsync(x => x.CandidatureId == candidatureId);
            if (c == null) return (null, false, "Candidature introuvable.");
            if (!string.IsNullOrEmpty(c.ParticipantId)) return (c.ParticipantId, false, null);

            var prenom = (c.Prenom ?? "").Trim();
            var nom = (c.Nom ?? "").Trim();
            if (nom.Length == 0) return (null, false, "La candidature n'a pas de nom : complétez-la avant l'inscription.");

            var homonymes = await _context.Users
                .Where(u => u.LastName.Trim().ToLower() == nom.ToLower() && u.Firstname.Trim().ToLower() == prenom.ToLower())
                .Select(u => new { u.Id, u.Birthday })
                .ToListAsync();
            if (homonymes.Count > 0)
            {
                var meme = c.DateNaissance.HasValue
                    ? homonymes.FirstOrDefault(h => h.Birthday.Date == c.DateNaissance.Value.Date)
                    : null;
                if (meme != null)
                {
                    c.ParticipantId = meme.Id;
                    return (meme.Id, false, null);
                }
                if (!c.DateNaissance.HasValue)
                    return (null, false, $"Une fiche participant·e existe déjà au nom de {prenom} {nom} : " +
                                         "liez-la dans la candidature (ou indiquez la date de naissance) avant l'inscription.");
            }

            // Identifiant de connexion unique : l'e-mail s'il est libre, sinon un identifiant généré.
            var email = string.IsNullOrWhiteSpace(c.Email) ? null : c.Email.Trim();
            string userName = email ?? "";
            if (userName.Length == 0 || await _context.Users.AnyAsync(u => u.NormalizedUserName == userName.ToUpperInvariant()))
                userName = $"participant-{Guid.NewGuid():N}".Substring(0, 24);

            var civilite = (c.Civilite ?? "").ToLowerInvariant();
            var genres = await _context.Genders.AsNoTracking().ToListAsync();
            bool Correspond(string nomGenre, params string[] mots) => mots.Any(m => nomGenre.ToLowerInvariant().Contains(m));
            var genre = civilite == "madame" ? genres.FirstOrDefault(g => Correspond(g.GenderName, "fem", "fém", "female", "madame"))
                      : civilite == "monsieur" ? genres.FirstOrDefault(g => Correspond(g.GenderName, "hom", "male", "masc", "monsieur") && !Correspond(g.GenderName, "fem", "female"))
                      : null;
            genre ??= genres.FirstOrDefault(g => Correspond(g.GenderName, "unknown", "inconnu", "non")) ?? genres.OrderBy(g => g.GenderId).FirstOrDefault();
            if (genre == null) return (null, false, "Aucun genre n'est configuré dans la base : impossible de créer la fiche.");

            var affiliation = await _context.TypeAffiliations.AsNoTracking()
                .Where(t => t.Code == "STG" || t.Libelle == "Stagiaire")
                .Select(t => (int?)t.TypeAffiliationId)
                .FirstOrDefaultAsync();

            var user = new ApplicationUser
            {
                Firstname = prenom,
                LastName = nom,
                UserName = userName,
                NormalizedUserName = userName.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email?.ToUpperInvariant(),
                PhoneNumber = string.IsNullOrWhiteSpace(c.Telephone) ? null : c.Telephone.Trim(),
                Birthday = c.DateNaissance?.Date ?? default,
                Nationality = c.Origine,
                Adresse = c.Adresse,
                BeneficiaireDe = c.Mandant,
                AssistantSocialEmail = c.AssistantSocial?.Email,
                ContratMaori = c.ContratMaori,
                GenderId = genre.GenderId,
                TypeAffiliationId = affiliation,
                SecurityStamp = Guid.NewGuid().ToString("N").ToUpperInvariant(),
                ConcurrencyStamp = Guid.NewGuid().ToString(),
            };
            _context.Users.Add(user);
            c.ParticipantId = user.Id;
            await _context.SaveChangesAsync();
            return (user.Id, true, null);
        }

        // Retire une inscription (les présences déjà saisies ne sont pas touchées). La candidature
        // passée à « Inscrit-e » pour cette session reprend son statut d'avant. Sans SaveChanges.
        public async Task<bool> RetirerInscription(int sessionId, string studentId)
        {
            var ss = await _context.SessionStudents.Include(x => x.Session)
                .SingleOrDefaultAsync(x => x.SessionId == sessionId && x.StudentId == studentId);
            if (ss == null) return false;
            _context.SessionStudents.Remove(ss);

            if (ss.Session != null)
            {
                var key = $"{ss.Session.DateStart.Year}-{ss.Session.SessionNumberId}";
                var candidatures = await _context.Candidatures.Include(c => c.StatutChanges)
                    .Where(c => c.ParticipantId == studentId && c.Statut == "Inscrit-e" && c.SessionsVisees.Contains(key))
                    .ToListAsync();
                foreach (var c in candidatures)
                {
                    var avant = c.StatutChanges?
                        .Where(h => h.Statut == "Inscrit-e")
                        .OrderByDescending(h => h.ChangedAt)
                        .Select(h => h.AncienStatut)
                        .FirstOrDefault();
                    if (string.IsNullOrWhiteSpace(avant) || avant == "Inscrit-e") avant = "À évaluer";
                    _context.CandidatureStatutChanges.Add(new CandidatureStatutChange
                    {
                        CandidatureId = c.CandidatureId,
                        AncienStatut = c.Statut,
                        Statut = avant,
                        Commentaire = "Inscription annulée",
                        ChangedAt = DateTime.UtcNow,
                        ChangedByUserId = _auteurId,
                    });
                    c.Statut = avant;
                    c.UpdatedAt = DateTime.UtcNow;
                    c.UpdatedByName = await AuteurNom();
                }
            }
            return true;
        }
    }
}
