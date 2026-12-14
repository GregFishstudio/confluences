/**
 * Projet: Gestion des stagiaires
 * Auteur : Tim Allemann
 * Date : 16.09.2020
 * Description : Contrôleur permettant le CRUD sur la table Entreprises
 * Fichier : EntrepriseController.cs
 **/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Confluences.Persistence;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using AutoMapper;
using Api.ViewModel;
using Api.Utility;
using Confluences.Domain.Entities;

namespace Api.Controllers
{
    [Authorize(Policy = "Teacher")]
    [Route("api/[controller]")]
    [ApiController]
    public class EntrepriseController : ControllerBase
    {
        private readonly ConfluencesDbContext _context;
        private readonly IMapper _mapper;

        public EntrepriseController(ConfluencesDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // Modèle du filtre entreprise
        public class Filter
        {
            public List<int?> domaines { get; set; }
            public List<int?> metiers { get; set; }
            public List<int?> offres { get; set; }
            public string city { get; set; }
            public string codePostal { get; set; }
            public string nom { get; set; }
            public DateTime? dateModification { get; set; }
            public string createur { get; set; }
        }

        // GET: api/Entreprise
        [HttpGet]
        public async Task<ActionResult<IEnumerable<EntrepriseVm>>> GetEntreprises([FromQuery] Filter filter)
        {
            var query = _context.Entreprises
                                .Include(e => e.TypeMoyen)
                                .Include(e => e.TypeEntreprise)
                                .Include(e => e.EntrepriseOffres)
                                    .ThenInclude(e => e.TypeOffre)
                                .Include(e => e.EntrepriseMetiers)
                                    .ThenInclude(e => e.TypeMetier)
                                .Include(e => e.EntrepriseDomaines)
                                    .ThenInclude(e => e.TypeDomaine)
                                .Include(e => e.Stages)
                                    .ThenInclude(s => s.Stagiaire)
                                .Include(e => e.Stages)
                                    .ThenInclude(s => s.TypeMetier)
                                .Include(s => s.Contacts)
                                .Include(s => s.LastContacts);

            var entreprises = await query
                                .Where(e => e.DateLastRecall >= DateTime.Now.AddMonths(-2).AddDays(-1) && e.DateLastRecall <= DateTime.Now)
                                .OrderBy(e => e.DateLastRecall)
                                    .ThenBy(e => e.Nom)
                                .AsNoTracking()
                                .ToListAsync();

            var others = await query
                                .Where(e => !(e.DateLastRecall >= DateTime.Now.AddMonths(-2).AddDays(-1) && e.DateLastRecall <= DateTime.Now) || e.DateLastRecall == null)
                                .OrderBy(e => e.Nom)
                                .AsNoTracking()
                                .ToListAsync();

            entreprises.AddRange(others);
            // Si des paramètres existent, il faut les appliquer
            if (filter.domaines != null) {
                //entreprises = entreprises.Where(e => filter.domaines.Contains(e.TypeDomaineId)).ToList();
                entreprises = entreprises.Where(e => e.EntrepriseDomaines.Any(x => filter.domaines.Contains(x.TypeDomaineId))).ToList();
            }
            if (filter.metiers != null)
            {
                entreprises = entreprises.Where(e => e.EntrepriseMetiers.Any(x => filter.metiers.Contains(x.TypeMetierId))).ToList();
            }
            if (filter.offres != null)
            {
                entreprises = entreprises.Where(e => e.EntrepriseOffres.Any(x => filter.offres.Contains(x.TypeOffreId))).ToList();
            }
            if (!string.IsNullOrEmpty(filter.city))
            {
                entreprises = entreprises.Where(e => e.Ville.ToLower().Contains(filter.city.ToLower())).ToList();
            }
            if (!string.IsNullOrEmpty(filter.codePostal))
            {
                entreprises = entreprises.Where(e => e.CodePostal == filter.codePostal).ToList();
            }
            if (!string.IsNullOrEmpty(filter.nom))
            {
                entreprises = entreprises.Where(e => e.Nom.ToUpper().Contains(filter.nom.ToUpper())).ToList();
            }
            if (filter.dateModification != null)
            {
                entreprises = entreprises.Where(e => e.DateCreation > filter.dateModification).ToList();
            }
            if (filter.createur != null)
            {
                entreprises = entreprises.Where(e => e.CreateurId == filter.createur).ToList();
            }
            var entreprisesV = entreprises.Select(_mapper.Map<Entreprise, EntrepriseVm>).ToList();
            foreach (var entreprise in entreprisesV)
            {
                foreach (var entrepriseDomaine in entreprise.EntrepriseDomaines)
                {
                    entreprise.Domaines += entrepriseDomaine.TypeDomaine.Libelle + " / ";
                }
                if (entreprise.Domaines != null)
                {
                    entreprise.Domaines = entreprise.Domaines.Remove(entreprise.Domaines.Length - 2);
                }
                entreprise.TotalInterships = await _context.Stages.Where(x => x.EntrepriseId == entreprise.EntrepriseId).CountAsync();
            }
            return entreprisesV;
        }



        // GET: api/Entreprise/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Entreprise>> GetEntrepris(int id)
        {
            var entrepris = await _context.Entreprises
                                .Include(e => e.TypeMoyen)
                                .Include(e => e.TypeEntreprise)
                                .Include(e => e.EntrepriseOffres)
                                    .ThenInclude(e => e.TypeOffre)
                                .Include(e => e.EntrepriseMetiers)
                                    .ThenInclude(e => e.TypeMetier)
                                .Include(e => e.EntrepriseDomaines)
                                    .ThenInclude(e => e.TypeDomaine)
                                .Include(e => e.Stages)
                                    .ThenInclude(s => s.Stagiaire)
                                .Include(e => e.Stages)
                                    .ThenInclude(s => s.TypeMetier)
                                .Include(s => s.Contacts)
                                .Include(s => s.LastContacts)
                                .AsNoTracking()
                                .Where(e => e.EntrepriseId == id)
                                .SingleOrDefaultAsync();

            if (entrepris == null)
            {
                return NotFound();
            }

            entrepris.Stages = entrepris.Stages.OrderByDescending(s => s.Debut).ToList();
            entrepris.LastContacts = entrepris.LastContacts.OrderByDescending(s => s.DateOfContact).ToList();

            return entrepris;
        }

        // PUT: api/Entreprise/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for
        // more details, see https://go.microsoft.com/fwlink/?linkid=2123754.
        [HttpPut("{id}")]
        public async Task<IActionResult> PutEntrepris(int id, Entreprise entrepris)
        {
            if (id != entrepris.EntrepriseId)
            {
                return BadRequest();
            }

            entrepris.UpdatedAt = DateTime.UtcNow;
            entrepris.UpdatedByName = await SuiviModif.NomAsync(_context, User);
            _context.Entry(entrepris).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!EntreprisExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            // Pour l'affichage « Mis à jour le … par … » sans recharger la fiche.
            return Ok(new { entrepris.UpdatedAt, entrepris.UpdatedByName });
        }

        // POST: api/Entreprise
        // To protect from overposting attacks, enable the specific properties you want to bind to, for
        // more details, see https://go.microsoft.com/fwlink/?linkid=2123754.
        [HttpPost]
        public async Task<ActionResult<Entreprise>> PostEntrepris(Entreprise entreprise)
        {
            entreprise.DateCreation = DateTime.Now;

            string userId = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier).Value;
            entreprise.CreateurId = userId;
            entreprise.UpdatedAt = DateTime.UtcNow;
            entreprise.UpdatedByName = await SuiviModif.NomAsync(_context, User);

            _context.Entreprises.Add(entreprise);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetEntrepris", new { id = entreprise.EntrepriseId }, entreprise);
        }

        // DELETE: api/Entreprise/5
        [HttpDelete("{id}")]
        public async Task<ActionResult<Entreprise>> DeleteEntrepris(int id)
        {
            var entrepris = await _context.Entreprises.Include(e => e.Stages).Where(e => e.EntrepriseId == id).SingleOrDefaultAsync();
            if (entrepris == null)
            {
                return NotFound();
            }

            _context.Entreprises.Remove(entrepris);
            await _context.SaveChangesAsync();

            return entrepris;
        }

        private bool EntreprisExists(int id)
        {
            return _context.Entreprises.Any(e => e.EntrepriseId == id);
        }
    }
}
