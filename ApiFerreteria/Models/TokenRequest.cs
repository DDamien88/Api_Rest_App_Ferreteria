using System.ComponentModel.DataAnnotations;

namespace FerreteriaAPI.DTOs
{
    // DTO utilizado para enviar el Token de Firebase desde el dispositivo Android.
    public class TokenRequest
    {
        [Required]
        public int UsuarioId { get; set; }
        
        [Required]
        public string DeviceToken { get; set; }
    }
}