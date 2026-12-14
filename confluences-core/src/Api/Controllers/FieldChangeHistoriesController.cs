using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Confluences.Persistence;

namespace Api.Controllers
{
    [Authorize(Policy = "Teacher")]
    [Route("api/[controller]")]
    [ApiController]
    public class FieldChangeHistoriesController : ControllerBase
    {
        private readonly ConfluencesDbContext _context;

        public FieldChangeHistoriesController(ConfluencesDbContext context)
        {
            _context = context;
        }

        // GET: api/FieldChangeHistories?entityType=ApplicationUser&entityId=abc&fieldName=AssistantSocialEmail
        [HttpGet]
        public async Task<IActionResult> GetHistory(
            [FromQuery] string entityType,
            [FromQuery] string entityId,
            [FromQuery] string fieldName)
        {
            var history = await _context.FieldChangeHistories
                .AsNoTracking()
                .Include(h => h.ChangedByUser)
                .Where(h => h.EntityType == entityType && h.EntityId == entityId && h.FieldName == fieldName)
                .OrderByDescending(h => h.ChangedAt)
                .Select(h => new
                {
                    h.FieldChangeHistoryId,
                    h.OldValue,
                    h.NewValue,
                    h.ChangedAt,
                    ChangedByName = h.ChangedByUser != null
                        ? h.ChangedByUser.Firstname + " " + h.ChangedByUser.LastName
                        : null,
                })
                .ToListAsync();

            return Ok(history);
        }

        // DELETE: api/FieldChangeHistories/12
        // Supprime une entrée saisie par erreur. L'historique des Inscriptions (candidatures) reste
        // intouchable : il n'est pas stocké ici (CandidatureStatutChanges), et les entrées liées
        // aux candidatures sont refusées par sécurité.
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEntry(int id)
        {
            var h = await _context.FieldChangeHistories.FindAsync(id);
            if (h == null) return NotFound();
            if (h.EntityType.StartsWith("Candidature")) return BadRequest("L'historique des inscriptions est conservé.");
            _context.FieldChangeHistories.Remove(h);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
