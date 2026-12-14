using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Confluences.Domain.Entities
{
    // Raison pour laquelle un·e participant·e n'a eu aucun accompagnement pendant une session
    // (Accomp. & Ateliers : les personnes sans accompagnement sont signalées).
    public class AccompagnementRaison
    {
        [Key]
        public int AccompagnementRaisonId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        [ForeignKey(nameof(UserId))]
        public virtual ApplicationUser? User { get; set; }

        public int Annee { get; set; }
        public int SessionNumber { get; set; }

        public string Raison { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        [StringLength(200)]
        public string? UpdatedByName { get; set; }
    }
}
