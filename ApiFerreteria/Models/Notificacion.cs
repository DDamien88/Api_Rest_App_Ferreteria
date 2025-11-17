using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FerreteriaAPI.Models
{
    [Table("notificaciones")]
    public class Notificacion
    {
        [Key]
        [Column("idNotificacion")]
        public int Id { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [Column("titulo")]
        [StringLength(150)]
        public string? Titulo { get; set; }

        [Column("mensaje")]
        public string? Mensaje { get; set; }

        [Column("leida")]
        public bool Leida { get; set; } = false;

        [Column("fecha")]
        public DateTime Fecha { get; set; }

        [ForeignKey(nameof(UsuarioId))]
        public Usuario? Usuario { get; set; } = null!;
    }
}
