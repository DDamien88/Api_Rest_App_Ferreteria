namespace FerreteriaAPI.Models
{
    /// <summary>
    /// Modelo de solicitud usado para enviar notificaciones push y guardar en base.
    /// </summary>
    public class NotificacionRequest
    {
        public int UsuarioId { get; set; }
        public string Titulo { get; set; }
        public string Mensaje { get; set; }
        public string? DeviceToken { get; set; }
    }
}