using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Authorization;
using Confluences.Persistence;
using Confluences.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Api.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class AccompanyingController : ControllerBase
    {
        private readonly ConfluencesDbContext _context;
        private readonly ILogger<AccompanyingController> _logger;

        public AccompanyingController(
            ConfluencesDbContext context,
            ILogger<AccompanyingController> logger)
        {
            _context = context;
            _logger  = logger;
        }

        // ── DTOs ──────────────────────────────────────────────────────────────
        public class SyncRequestDto
        {
            public string       UserId      { get; set; }
            public string       ActivityKey { get; set; }
            public List<string> Dates       { get; set; }
            public string       PeriodStart { get; set; }
            public string       PeriodEnd   { get; set; }
        }

        public class RaisonDto
        {
            public string UserId        { get; set; } = string.Empty;
            public int    Annee         { get; set; }
            public int    SessionNumber { get; set; }
            public string? Raison       { get; set; }
        }

        // ── PERSONNES SANS ACCOMPAGNEMENT : raison ───────────────────────────
        // GET api/accompanying/raisons?annee=2026&session=4
        [HttpGet("raisons")]
        public async Task<IActionResult> GetRaisons([FromQuery] int annee, [FromQuery] int session)
        {
            var list = await _context.AccompagnementRaisons.AsNoTracking()
                .Where(r => r.Annee == annee && r.SessionNumber == session)
                .Select(r => new { r.UserId, r.Raison, r.UpdatedAt, r.UpdatedByName })
                .ToListAsync();
            return Ok(list);
        }

        // PUT api/accompanying/raisons — crée, modifie ou (raison vide) supprime.
        [HttpPut("raisons")]
        public async Task<IActionResult> PutRaison([FromBody] RaisonDto dto)
        {
            if (string.IsNullOrEmpty(dto.UserId)) return BadRequest("Participant·e manquant·e.");
            var r = await _context.AccompagnementRaisons.FirstOrDefaultAsync(x =>
                x.UserId == dto.UserId && x.Annee == dto.Annee && x.SessionNumber == dto.SessionNumber);
            var texte = dto.Raison?.Trim();
            if (string.IsNullOrEmpty(texte))
            {
                if (r != null) _context.AccompagnementRaisons.Remove(r);
                await _context.SaveChangesAsync();
                return NoContent();
            }
            if (r == null)
            {
                r = new AccompagnementRaison { UserId = dto.UserId, Annee = dto.Annee, SessionNumber = dto.SessionNumber };
                _context.AccompagnementRaisons.Add(r);
            }
            var auteurId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var auteur = auteurId == null ? null : await _context.Users.AsNoTracking()
                .Where(u => u.Id == auteurId).Select(u => u.Firstname + " " + u.LastName).FirstOrDefaultAsync();
            r.Raison = texte;
            r.UpdatedAt = DateTime.UtcNow;
            r.UpdatedByName = auteur?.Trim();
            await _context.SaveChangesAsync();
            return Ok(new { r.UserId, r.Raison, r.UpdatedAt, r.UpdatedByName });
        }

        // ── COLONNES ──────────────────────────────────────────────────────────

        [HttpGet("columns")]
        public async Task<IActionResult> GetColumns()
        {
            try
            {
                var columns = await _context.MatrixColumns
                    .OrderBy(c => c.Type ?? "")
                    .ThenBy(c => c.DisplayOrder)
                    .Select(c => new
                    {
                        id           = c.Id,
                        key          = c.Key   ?? "",
                        label        = c.Label ?? "Sans nom",
                        type         = c.Type  ?? "acco",
                        displayOrder = c.DisplayOrder,
                    })
                    .ToListAsync();

                return Ok(columns);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des colonnes");
                return StatusCode(500, ex.Message);
            }
        }

        [HttpDelete("columns/{id}")]
        public async Task<IActionResult> DeleteColumn(int id)
        {
            var col = await _context.MatrixColumns.FindAsync(id);
            if (col == null) return NotFound($"Colonne {id} introuvable.");
            _context.MatrixColumns.Remove(col);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpPost("columns")]
        public async Task<IActionResult> SaveColumns([FromBody] List<MatrixColumn> columns)
        {
            if (columns == null) return BadRequest("Liste de colonnes vide.");

            try
            {
                foreach (var col in columns)
                {
                    var existing = await _context.MatrixColumns
                        .FirstOrDefaultAsync(c => c.Key == col.Key);

                    if (existing != null)
                    {
                        existing.Label        = col.Label;
                        existing.DisplayOrder = col.DisplayOrder;
                        existing.Type         = col.Type;
                    }
                    else
                    {
                        col.Id = 0;
                        _context.MatrixColumns.Add(col);
                    }
                }

                await _context.SaveChangesAsync();
                return Ok(new { message = "Structure mise à jour" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la sauvegarde des colonnes");
                return StatusCode(500, ex.Message);
            }
        }

        // ── RÉSUMÉ DES ACTIVITÉS POUR LE BILAN ───────────────────────────────
        // GET /api/accompanying/summary/{userId}?year=2026&quarter=1&startDate=&endDate=
        // Retourne les activités (label, type, count) sur la période demandée.
        // startDate/endDate (dates réelles de la session, ex. link.session.dateStart/dateEnd)
        // sont prioritaires quand fournies ; sinon on retombe sur le trimestre calendaire, qui
        // ne correspond en général PAS aux vraies dates d'une session (fallback grossier).

        [HttpGet("summary/{userId}")]
        public async Task<IActionResult> GetSummary(
            string userId,
            [FromQuery] int year,
            [FromQuery] string quarter,
            [FromQuery] string startDate = null,
            [FromQuery] string endDate = null)
        {
            DateTime periodStart, periodEnd;
            if (!string.IsNullOrEmpty(startDate) && !string.IsNullOrEmpty(endDate)
                && DateTime.TryParse(startDate, out var s) && DateTime.TryParse(endDate, out var e))
            {
                periodStart = s.Date;
                periodEnd   = e.Date;
            }
            else
            {
                // Normaliser "T1" → 1
                if (!quarter.StartsWith("T")) quarter = $"T{quarter}";
                int q = int.TryParse(quarter.Replace("T", ""), out var n)
                    ? Math.Max(1, Math.Min(4, n))
                    : 1;

                // Dates du trimestre calendaire (fallback grossier — pas de SessionFormation)
                periodStart = new DateTime(year, (q - 1) * 3 + 1, 1);
                periodEnd   = periodStart.AddMonths(3).AddDays(-1);
            }

            // Agrégation des présences par activité
            var presences = await _context.AccompanyingPresences
                .Where(ap =>
                    ap.UserId == userId &&
                    ap.Date   >= periodStart &&
                    ap.Date   <= periodEnd)
                .GroupBy(ap => ap.ActivityName)
                .Select(g => new { ActivityKey = g.Key, Count = g.Count() })
                .ToListAsync();

            if (!presences.Any())
                return Ok(new List<object>());

            var keys = presences.Select(p => p.ActivityKey).ToList();
            var cols = await _context.MatrixColumns
                .Where(c => keys.Contains(c.Key))
                .Select(c => new { c.Key, c.Label, c.Type })
                .ToListAsync();

            var result = presences
                .Join(cols,
                    p => p.ActivityKey,
                    c => c.Key,
                    (p, c) =>
                    {
                        var lbl  = c.Label;
                        var typ  = c.Type;
                        var key  = c.Key;
                        return new
                        {
                            activityKey = key,
                            label       = lbl,
                            type        = typ,
                            count       = p.Count,
                        };
                    })
                .OrderBy(x => x.type)
                .ThenBy(x => x.label)
                .ToList();

            return Ok(result);
        }

        // ── MATRICE DE PRÉSENCES ──────────────────────────────────────────────

        [HttpGet("matrix")]
        public async Task<IActionResult> GetMatrix(
            [FromQuery] DateTime start,
            [FromQuery] DateTime end)
        {
            try
            {
                var data = await _context.AccompanyingPresences
                    .Where(ap => ap.Date >= start && ap.Date <= end)
                    .Select(ap => new { ap.UserId, ap.ActivityName, ap.Date })
                    .ToListAsync();

                var result = data
                    .GroupBy(x => new { x.UserId, x.ActivityName })
                    .Select(g => new
                    {
                        UserId      = g.Key.UserId,
                        ActivityKey = g.Key.ActivityName,
                        Dates       = g.Select(x => x.Date.ToString("yyyy-MM-dd")).ToList(),
                    });

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération de la matrice");
                return StatusCode(500, ex.Message);
            }
        }

        [HttpPost("sync-dates")]
        public async Task<IActionResult> SyncDates([FromBody] SyncRequestDto request)
        {
            if (request == null || string.IsNullOrEmpty(request.UserId))
                return BadRequest("Données invalides : UserId manquant.");

            try
            {
                var periodStart = DateTime.Parse(request.PeriodStart).Date;
                var periodEnd   = DateTime.Parse(request.PeriodEnd).Date;

                var existing = await _context.AccompanyingPresences
                    .Where(ap =>
                        ap.UserId       == request.UserId      &&
                        ap.ActivityName == request.ActivityKey &&
                        ap.Date         >= periodStart         &&
                        ap.Date         <= periodEnd)
                    .ToListAsync();

                var newDatesSet = request.Dates
                    .Select(d => DateTime.Parse(d).Date)
                    .ToHashSet();

                var toDelete = existing
                    .Where(e => !newDatesSet.Contains(e.Date.Date))
                    .ToList();
                if (toDelete.Any())
                    _context.AccompanyingPresences.RemoveRange(toDelete);

                var existingDatesSet = existing
                    .Select(e => e.Date.Date)
                    .ToHashSet();

                var toAdd = request.Dates
                    .Select(d => DateTime.Parse(d).Date)
                    .Where(d => !existingDatesSet.Contains(d))
                    .Distinct()
                    .Select(d => new AccompanyingPresence
                    {
                        UserId       = request.UserId,
                        ActivityName = request.ActivityKey,
                        Date         = d,
                        IsPresent    = true,
                        Notes        = "",
                    })
                    .ToList();

                if (toAdd.Any())
                    await _context.AccompanyingPresences.AddRangeAsync(toAdd);

                await _context.SaveChangesAsync();
                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la synchronisation des dates");
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}