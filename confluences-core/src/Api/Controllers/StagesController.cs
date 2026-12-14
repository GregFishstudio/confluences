/**
 * Projet: Gestion des stagiaires
 * Auteur : Tim Allemann
 * Date : 16.09.2020
 * Description : Contrôleur permettant le CRUD sur la table Stages
 * Fichier : StagesController.cs
 **/

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Confluences.Persistence;
using Microsoft.AspNetCore.Authorization;
using System;
using Confluences.Domain.Entities;
using Syncfusion.XlsIO;
using System.IO;
using System.Security.Claims;
using Api.Utility;

namespace Api.Controllers
{
    [Authorize(Policy = "Teacher")]
    [Route("api/[controller]")]
    [ApiController]
    public class StagesController : ControllerBase
    {
        private readonly ConfluencesDbContext _context;

        public StagesController(ConfluencesDbContext context)
        {
            _context = context;
        }

        // Modèle du filtre entreprise
        public class Filter
        {
            public string nom { get; set; }
            public int? typeMetierId { get; set; }
            public int? typeIntershipActivityId { get; set; }
            public int? entrepriseId { get; set; }
            public string stagiaireId { get; set; }
            public int? year { get; set; }
            public DateTime? dateDebut { get; set; }
            public DateTime? dateFin { get; set; }
            public int? typeStageId { get; set; }
            public int? typeAnnonceId { get; set; }
            public int? sessionId { get; set; }

        }

        // GET: api/Stages
        [HttpGet]
        public async Task<IEnumerable<Stage>> GetStages([FromQuery] Filter filter)
        {
            return await GetFilteredStagesAsync(filter);
        }

        // GET: api/Stages/export
        [HttpGet("export")]
        public async Task<FileStreamResult> GetExportedInternships([FromQuery] Filter filter)
        {
            var stages = (await GetFilteredStagesAsync(filter)).ToList();

            //New instance of ExcelEngine is created equivalent to launching Microsoft Excel with no workbooks open
            //Instantiate the spreadsheet creation engine
            using (ExcelEngine excelEngine = new ExcelEngine())
            {
                //Instantiate the Excel application object
                IApplication application = excelEngine.Excel;

                //Assigns default application version
                application.DefaultVersion = ExcelVersion.Excel2010;

                //A new workbook is created equivalent to creating a new workbook in Excel
                //Create a workbook with 1 worksheet
                IWorkbook workbook = application.Workbooks.Create(1);

                //Access first worksheet from the workbook
                IWorksheet worksheet = workbook.Worksheets[0];

                //Adding text to a cell
                worksheet.Range[1, 1].Text = "Id";
                worksheet.Range[1, 2].Text = "Type d'activité";
                worksheet.Range[1, 3].Text = "Métier";
                worksheet.Range[1, 4].Text = "Entreprise";
                worksheet.Range[1, 5].Text = "Personne";
                worksheet.Range[1, 6].Text = "Année";
                worksheet.Range[1, 7].Text = "Début";
                worksheet.Range[1, 8].Text = "Fin";
                worksheet.Range[1, 9].Text = "Session";
                worksheet.Range[1, 10].Text = "Type";
                worksheet.Range[1, 11].Text = "Annonce";

                for (int i = 0; i < stages.Count(); i++)
                {
                    worksheet.Range[i + 2, 1].Number = stages[i].StageId;
                    worksheet.Range[i + 2, 2].Text = stages[i].TypeIntershipActivity?.Nom;
                    worksheet.Range[i + 2, 3].Text = stages[i].TypeMetier?.Libelle;
                    worksheet.Range[i + 2, 4].Text = stages[i].Entreprise?.Nom;
                    worksheet.Range[i + 2, 5].Text = string.Concat(stages[i].Stagiaire?.Firstname, " ", stages[i].Stagiaire?.LastName);
                    worksheet.Range[i + 2, 6].Number = stages[i].Debut.Year;
                    worksheet.Range[i + 2, 7].DateTime = stages[i].Debut;
                    if (stages[i].Fin.HasValue)
                    {
                        worksheet.Range[i + 2, 8].DateTime = (DateTime)stages[i].Fin;
                    }
                    worksheet.Range[i + 2, 9].Text = stages[i].Session?.Description;
                    worksheet.Range[i + 2, 10].Text = stages[i].TypeStage?.Nom;
                    worksheet.Range[i + 2, 11].Text = stages[i].TypeAnnonce?.Libelle;
                }

                //Save the workbook to stream
                MemoryStream outputStream = new MemoryStream();
                workbook.SaveAs(outputStream);
                outputStream.Position = 0;

                return File(outputStream, "application/excel", "Output.xlsx");
            }


        }

        // GET: api/Stages/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Stage>> GetStage(int id)
        {
            var stage = await _context.Stages
                .Include(s => s.TypeMetier)
                .Include(s => s.StageFiles)
                .Include(s => s.TypeIntershipActivity)
                .Include(s => s.Entreprise)
                .Include(s => s.Stagiaire)
                .Include(s => s.TypeAnnonce)
                .Include(s => s.TypeStage)
                .Include(s => s.Session)
                    .ThenInclude(x => x.SchoolClassRoom)
                .FirstOrDefaultAsync(s=> s.StageId == id);

            if (stage == null)
            {
                return NotFound();
            }

            return stage;
        }

        // PUT: api/Stages/5
        // Seuls les champs de l'expérience sont repris (pas le graphe d'objets envoyé par l'écran,
        // fichiers compris). Les versions successives de « Notes et suivi » sont conservées dans
        // l'historique des champs (FieldChangeHistory), datées et signées.
        [HttpPut("{id}")]
        public async Task<IActionResult> PutStage(int id, Stage stage)
        {
            if (id != stage.StageId) return BadRequest();
            var s = await _context.Stages.FindAsync(id);
            if (s == null) return NotFound();

            var auteur = User.FindFirstValue(ClaimTypes.NameIdentifier);
            void Historiser(string champ, string? avant, string? apres)
            {
                if ((avant ?? "").Trim() == (apres ?? "").Trim()) return;
                _context.FieldChangeHistories.Add(new FieldChangeHistory
                {
                    EntityType = "Stage", EntityId = id.ToString(), FieldName = champ,
                    OldValue = avant, NewValue = apres, ChangedByUserId = auteur, ChangedAt = DateTime.UtcNow,
                });
            }
            Historiser(nameof(Stage.Remarque), s.Remarque, stage.Remarque);
            Historiser(nameof(Stage.Bilan), s.Bilan, stage.Bilan);
            Historiser(nameof(Stage.ActionSuivi), s.ActionSuivi, stage.ActionSuivi);

            CopierChamps(stage, s);
            s.UpdatedAt = DateTime.UtcNow;
            s.UpdatedByName = await SuiviModif.NomAsync(_context, User);
            await _context.SaveChangesAsync();
            // Pour l'affichage « Mis à jour le … par … » sans recharger la fiche.
            return Ok(new { s.UpdatedAt, s.UpdatedByName });
        }

        private static void CopierChamps(Stage src, Stage dst)
        {
            dst.Nom = string.IsNullOrWhiteSpace(src.Nom) ? null : src.Nom.Trim();
            dst.Debut = src.Debut;
            dst.Fin = src.Fin;
            dst.Bilan = src.Bilan;
            dst.ActionSuivi = src.ActionSuivi;
            dst.Remarque = src.Remarque;
            dst.Rapport = src.Rapport;
            dst.Attestation = src.Attestation;
            dst.Repas = src.Repas;
            dst.Trajets = src.Trajets;
            dst.HasContract = src.HasContract;
            dst.DefraiementRequis = src.DefraiementRequis;
            dst.DefraiementPrecisions = src.DefraiementPrecisions;
            dst.AttestationRecue = src.AttestationRecue;
            dst.RapportRecu = src.RapportRecu;
            dst.StagiaireId = src.StagiaireId;
            dst.EntrepriseId = src.EntrepriseId;
            dst.CreateurId = src.CreateurId;
            dst.TypeMetierId = src.TypeMetierId;
            dst.TypeStageId = src.TypeStageId;
            dst.TypeIntershipActivityId = src.TypeIntershipActivityId;
            dst.HoraireMatin = src.HoraireMatin;
            dst.HoraireApresMidi = src.HoraireApresMidi;
            dst.HoraireSamedi = src.HoraireSamedi;
            dst.TypeAnnonceId = src.TypeAnnonceId;
            dst.SessionId = src.SessionId;
            dst.SessionsKeys = (src.SessionsKeys ?? new List<string>())
                .Where(k => !string.IsNullOrWhiteSpace(k)).Distinct().OrderBy(k => k).ToList();
        }

        // POST: api/Stages
        // Évite les doublons (double clic sur « Sauvegarder », nouvel essai après une erreur
        // réseau…) : une expérience identique (même personne, entreprise, métier, activité et date
        // de début) déjà enregistrée est renvoyée au lieu d'en créer une seconde.
        [HttpPost]
        public async Task<ActionResult<Stage>> PostStage(Stage stage)
        {
            var existante = await _context.Stages.AsNoTracking().FirstOrDefaultAsync(x =>
                x.StagiaireId == stage.StagiaireId && x.EntrepriseId == stage.EntrepriseId &&
                x.TypeMetierId == stage.TypeMetierId && x.TypeIntershipActivityId == stage.TypeIntershipActivityId &&
                x.Debut.Date == stage.Debut.Date);
            if (existante != null) return Ok(existante);

            var s = new Stage();
            CopierChamps(stage, s);
            s.UpdatedAt = DateTime.UtcNow;
            s.UpdatedByName = await SuiviModif.NomAsync(_context, User);
            _context.Stages.Add(s);
            await _context.SaveChangesAsync();
            return CreatedAtAction("GetStage", new { id = s.StageId }, s);
        }

        // GET: api/Stages/suivi
        // Liste « Expériences professionnelles » : passées, en cours et à venir, avec statut
        // d'annonce, AS de la personne et pièces manquantes (contrat dès l'enregistrement ;
        // attestation / rapport demandés une fois l'expérience terminée).
        [HttpGet("suivi")]
        public async Task<IActionResult> GetSuivi()
        {
            var stages = await _context.Stages.AsNoTracking()
                .Include(s => s.TypeMetier).Include(s => s.TypeIntershipActivity).Include(s => s.Entreprise)
                .Include(s => s.Stagiaire).Include(s => s.TypeAnnonce).Include(s => s.TypeStage)
                .Include(s => s.Session)
                .ToListAsync();
            var fichiers = (await _context.StageFiles.AsNoTracking()
                    .Select(f => new { f.StageId, f.Categorie, f.FileName })
                    .ToListAsync())
                .GroupBy(f => f.StageId)
                .ToDictionary(g => g.Key, g => g.ToList());
            var assistants = (await _context.AssistantsSociaux.AsNoTracking().ToListAsync())
                .Where(a => !string.IsNullOrWhiteSpace(a.Email))
                .GroupBy(a => a.Email.Trim().ToLower())
                .ToDictionary(g => g.Key, g => g.First());

            var today = DateTime.Today;
            var result = stages.Select(s =>
            {
                var f = fichiers.GetValueOrDefault(s.StageId) ?? new();
                bool A(string cat) => f.Any(x => string.Equals(x.Categorie, cat, StringComparison.OrdinalIgnoreCase));
                var terminee = s.Fin.HasValue && s.Fin.Value.Date < today;
                var manquantes = new List<string>();
                if (!A("Contrat") && s.HasContract != true) manquantes.Add("Contrat signé");
                if (terminee && s.Attestation == true && !A("Attestation") && !s.AttestationRecue) manquantes.Add("Attestation");
                if (terminee && s.Rapport == true && !A("Rapport") && !s.RapportRecu) manquantes.Add("Rapport");
                var asEmail = s.Stagiaire?.AssistantSocialEmail;
                var asInfo = string.IsNullOrWhiteSpace(asEmail) ? null : assistants.GetValueOrDefault(asEmail.Trim().ToLower());
                return new
                {
                    stageId = s.StageId,
                    nom = s.Nom,
                    activite = s.TypeIntershipActivity?.Nom,
                    metier = s.TypeMetier?.Libelle,
                    entreprise = s.Entreprise?.Nom,
                    entrepriseId = s.EntrepriseId,
                    stagiaireId = s.StagiaireId,
                    participant = s.Stagiaire == null ? null : $"{s.Stagiaire.Firstname} {s.Stagiaire.LastName}".Trim(),
                    assistantSocialEmail = asEmail,
                    assistantSocialNom = asInfo == null ? null : $"{asInfo.Prenom} {asInfo.Nom}".Trim(),
                    debut = s.Debut,
                    fin = s.Fin,
                    temporalite = s.Debut.Date > today ? "a_venir" : terminee ? "passee" : "en_cours",
                    sessionsKeys = s.SessionsKeys,
                    session = s.Session?.Description,
                    typeAnnonceId = s.TypeAnnonceId,
                    annonce = s.TypeAnnonce?.Libelle,
                    tauxOccupation = s.TypeStage?.Nom,
                    defraiementRequis = s.DefraiementRequis,
                    piecesManquantes = manquantes,
                    nbFichiers = f.Count,
                };
            }).OrderByDescending(x => x.debut).ToList();
            return Ok(result);
        }

        // POST: api/Stages/12/fusionner/15
        // Fusionne deux fiches en double sans rien perdre : la fiche gardée (id) complète ses champs
        // vides avec ceux de l'autre, les textes différents sont mis bout à bout, les fichiers et
        // l'historique sont rattachés à la fiche gardée, puis l'autre fiche est supprimée.
        [HttpPost("{id}/fusionner/{autreId}")]
        public async Task<IActionResult> Fusionner(int id, int autreId)
        {
            if (id == autreId) return BadRequest("Choisissez deux fiches différentes.");
            var garde = await _context.Stages.FindAsync(id);
            var autre = await _context.Stages.FindAsync(autreId);
            if (garde == null || autre == null) return NotFound();
            if (garde.StagiaireId != autre.StagiaireId) return BadRequest("Les deux expériences ne concernent pas la même personne.");

            static string? Texte(string? a, string? b)
            {
                if (string.IsNullOrWhiteSpace(b) || (a ?? "").Contains(b.Trim())) return a;
                if (string.IsNullOrWhiteSpace(a) || b.Contains(a.Trim())) return b;
                return $"{a.Trim()}\n\n— (fiche fusionnée) —\n{b.Trim()}";
            }
            garde.Nom ??= autre.Nom;
            if (autre.Debut < garde.Debut) garde.Debut = autre.Debut;
            if (!garde.Fin.HasValue || (autre.Fin.HasValue && autre.Fin > garde.Fin)) garde.Fin = autre.Fin ?? garde.Fin;
            garde.Bilan = Texte(garde.Bilan, autre.Bilan);
            garde.ActionSuivi = Texte(garde.ActionSuivi, autre.ActionSuivi);
            garde.Remarque = Texte(garde.Remarque, autre.Remarque);
            garde.Rapport = garde.Rapport == true || autre.Rapport == true;
            garde.Attestation = garde.Attestation == true || autre.Attestation == true;
            garde.Repas = garde.Repas == true || autre.Repas == true;
            garde.Trajets = garde.Trajets == true || autre.Trajets == true;
            garde.HasContract = garde.HasContract == true || autre.HasContract == true;
            garde.DefraiementRequis |= autre.DefraiementRequis;
            garde.DefraiementPrecisions = Texte(garde.DefraiementPrecisions, autre.DefraiementPrecisions);
            garde.AttestationRecue |= autre.AttestationRecue;
            garde.RapportRecu |= autre.RapportRecu;
            garde.EntrepriseId ??= autre.EntrepriseId;
            garde.TypeStageId ??= autre.TypeStageId;
            garde.TypeAnnonceId ??= autre.TypeAnnonceId;
            garde.SessionId ??= autre.SessionId;
            garde.CreateurId ??= autre.CreateurId;
            garde.HoraireMatin ??= autre.HoraireMatin;
            garde.HoraireApresMidi ??= autre.HoraireApresMidi;
            garde.HoraireSamedi ??= autre.HoraireSamedi;
            garde.SessionsKeys = garde.SessionsKeys.Concat(autre.SessionsKeys).Distinct().OrderBy(k => k).ToList();

            await _context.StageFiles.Where(f => f.StageId == autreId).ForEachAsync(f => f.StageId = id);
            var autreKey = autreId.ToString();
            await _context.FieldChangeHistories.Where(h => h.EntityType == "Stage" && h.EntityId == autreKey)
                .ForEachAsync(h => h.EntityId = id.ToString());
            _context.FieldChangeHistories.Add(new FieldChangeHistory
            {
                EntityType = "Stage", EntityId = id.ToString(), FieldName = "Fusion",
                OldValue = $"Fiche n° {autreId}", NewValue = $"fusionnée dans la fiche n° {id}",
                ChangedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier), ChangedAt = DateTime.UtcNow,
            });
            garde.UpdatedAt = DateTime.UtcNow;
            garde.UpdatedByName = await SuiviModif.NomAsync(_context, User);
            _context.Stages.Remove(autre);
            await _context.SaveChangesAsync();
            return Ok(new { stageId = id });
        }

        // GET: api/Stages/ByStagiaire/{stagiaireId}
        [HttpGet("ByStagiaire/{stagiaireId}")]
public async Task<IActionResult> GetStagesByStagiaire(string stagiaireId)
{
    var stages = await _context.Stages
        .Include(s => s.TypeMetier)
        .Include(s => s.Entreprise)
        .Include(s => s.Stagiaire)
        .Where(s => s.StagiaireId == stagiaireId)
        .OrderByDescending(s => s.Debut)
        .ToListAsync();

    return Ok(stages);
}


        // DELETE: api/Stages/5
        [HttpDelete("{id}")]
        public async Task<ActionResult<Stage>> DeleteStage(int id)
        {
            var stage = await _context.Stages.FindAsync(id);
            if (stage == null)
            {
                return NotFound();
            }

            _context.Stages.Remove(stage);
            await _context.SaveChangesAsync();

            return stage;
        }

        private bool StageExists(int id)
        {
            return _context.Stages.Any(e => e.StageId == id);
        }

        private async Task<IEnumerable<Stage>> GetFilteredStagesAsync(Filter filter)
        {
            // Start with all stages and their includes
            var stages = await _context.Stages
                                        .Include(s => s.TypeMetier)
                                        .Include(s => s.TypeIntershipActivity)
                                        .Include(s => s.Entreprise)
                                        .Include(s => s.Stagiaire)
                                        .Include(s => s.TypeAnnonce)
                                        .Include(s => s.TypeStage)
                                        .Include(s => s.Session)
                                            .ThenInclude(x => x.SchoolClassRoom)
                                        .AsNoTracking()
                                        .OrderByDescending(s => s.Debut)
                                        .ToListAsync();

            // Apply filters using ToList() on the materialized collection
            if (filter.nom != null)
            {
                stages = stages.Where(e => (e.Nom ?? "").ToUpper().Contains(filter.nom.ToUpper())).ToList();
            }

            if (filter.typeIntershipActivityId != null)
            {
                stages = stages.Where(e => e.TypeIntershipActivityId == filter.typeIntershipActivityId).ToList();
            }

            if (filter.typeMetierId != null)
            {
                stages = stages.Where(e => e.TypeMetierId == filter.typeMetierId).ToList();
            }

            if (filter.entrepriseId != null)
            {
                stages = stages.Where(e => e.EntrepriseId == filter.entrepriseId).ToList();
            }

           if (!string.IsNullOrEmpty(filter.stagiaireId))
{
    stages = stages.Where(e => e.StagiaireId == filter.stagiaireId).ToList();
}


            if (filter.year != null)
            {
                stages = stages.Where(e => e.Debut.Year == filter.year).ToList();
            }

            if (filter.dateDebut != null)
            {
                stages = stages.Where(e => e.Debut >= filter.dateDebut).ToList();
            }

            if (filter.dateFin != null)
            {
                stages = stages.Where(e => e.Fin <= filter.dateFin).ToList();
            }

            if (filter.typeStageId != null)
            {
                stages = stages.Where(e => e.TypeStageId == filter.typeStageId).ToList();
            }

            if (filter.typeAnnonceId != null)
            {
                // FIX: Comparing TypeAnnonceId (int?) with filter.typeAnnonceId (int?)
                stages = stages.Where(e => e.TypeAnnonceId == filter.typeAnnonceId).ToList();
            }

            if (filter.sessionId != null)
            {
                stages = stages.Where(e => e.SessionId == filter.sessionId).ToList();
            }

            return stages;
        }
    }
}