using Api.Utility;
using Confluences.Domain.Entities;
using Confluences.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using System.IO;
using System.Threading.Tasks;

namespace Api.Controllers
{
    [Authorize(Policy = "Teacher")]
    [Route("api/[controller]")]
    [ApiController]
    public class StageFilesController : ControllerBase
    {
        private readonly ConfluencesDbContext _context;

        public StageFilesController(ConfluencesDbContext context)
        {
            _context = context;
        }

        // GET: api/StageFiles/5
        // Téléchargement réservé aux personnes connectées (documents personnels : CV,
        // conventions, extraits de casier...) — n'était accessible à tous que par son numéro.
        [HttpGet("{id}")]
        public async Task<ActionResult> GetStageFile(int id)
        {
            var stageFile = await _context.StageFiles.FindAsync(id);

            if (stageFile == null)
            {
                return NotFound();
            }

            return File(stageFile.Data, stageFile.FileType, stageFile.FileName);
        }

        // POST: api/StageFiles
        // To protect from overposting attacks, enable the specific properties you want to bind to, for
        // more details, see https://go.microsoft.com/fwlink/?linkid=2123754.
        [HttpPost]
        public async Task<ActionResult<StageFile>> PostStageFile(IFormFile file, [FromForm]int stageId, [FromForm] string? categorie = null)
        {
            if (!AllowedDocumentTypes.IsAllowed(file))
                return BadRequest($"Format de fichier non accepté. Formats autorisés : {AllowedDocumentTypes.AllowedExtensionsLabel}");

            var stageFile = new StageFile()
            {
                FileName = file.FileName,
                FileType = file.ContentType,
                StageId = stageId,
                // Fichiers à joindre : Contrat / Attestation / Rapport / Autre
                Categorie = string.IsNullOrWhiteSpace(categorie) ? "Autre" : categorie.Trim(),
            };
            using (var ms = new MemoryStream())
            {
                file.CopyTo(ms);
                stageFile.Data = ms.ToArray();
            }

            _context.StageFiles.Add(stageFile);
            await MarquerStage(stageId);

            await _context.SaveChangesAsync();

            return CreatedAtAction("GetStageFile", new { id = stageFile.StageFileId },
                new { stageFile.StageFileId, stageFile.FileName, stageFile.FileType, stageFile.StageId, stageFile.Categorie });
        }

        // DELETE: api/StageFiles/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteStageFile(int id)
        {
            var stageFile = await _context.StageFiles.FindAsync(id);
            if (stageFile == null)
            {
                return NotFound();
            }

            _context.StageFiles.Remove(stageFile);
            await MarquerStage(stageFile.StageId);
            await _context.SaveChangesAsync();

            // Pas de renvoi du fichier supprimé (son contenu complet alourdissait la réponse).
            return NoContent();
        }

        // Ajout / retrait d'un fichier = modification de l'expérience (« Mis à jour le … par … »).
        private async Task MarquerStage(int stageId)
        {
            var stage = await _context.Stages.FindAsync(stageId);
            if (stage == null) return;
            stage.UpdatedAt = System.DateTime.UtcNow;
            stage.UpdatedByName = await SuiviModif.NomAsync(_context, User);
        }
    }
}
