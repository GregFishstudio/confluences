using System.Security.Claims;
using System.Threading.Tasks;
using Confluences.Persistence;

namespace Api.Utility
{
    // « Mis à jour le … par … » : nom de la personne connectée, enregistré « à plat » sur la
    // fiche modifiée (pas de jointure à faire pour un simple affichage, et le nom reste lisible
    // même si le compte est supprimé plus tard).
    public static class SuiviModif
    {
        public static async Task<string?> NomAsync(ConfluencesDbContext db, ClaimsPrincipal user)
        {
            var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(id)) return null;
            var u = await db.Users.FindAsync(id);
            if (u == null) return null;
            var nom = $"{u.Firstname} {u.LastName}".Trim();
            return nom.Length == 0 ? null : nom.Length > 200 ? nom.Substring(0, 200) : nom;
        }
    }
}
