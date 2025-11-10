using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FerreteriaAPI.Models
{
    // Tabla para almacenar los tokens de Firebase Cloud Messaging (FCM)
    // Un usuario puede tener múltiples tokens (uno por dispositivo).
    [Table("usuario_fcm_tokens")]
    public class UsuarioFCMToken
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [Required]
        [Column("fcm_token")]
        [MaxLength(255)] // Los tokens suelen ser largos
        public string Token { get; set; } = string.Empty;

        // Opcional: Para saber cuándo se registró o actualizó el token
        [Column("fecha_registro")]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        // Propiedad de navegación
        [ForeignKey(nameof(UsuarioId))]
        public Usuario? Usuario { get; set; }
    }
}
