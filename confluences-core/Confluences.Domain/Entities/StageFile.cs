using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Confluences.Domain.Entities
{
    public class StageFile
    {
        [Key]
        public int StageFileId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty;
        // "Contrat", "Attestation", "Rapport" ou "Autre" (Fichiers à joindre).
        [System.ComponentModel.DataAnnotations.StringLength(40)]
        public string? Categorie { get; set; }
        public byte[] Data { get; set; } = new byte[0];

        public int StageId { get; set; }
        [ForeignKey(nameof(StageId))]
        public virtual Stage? Stage { get; set; }
    }
}
