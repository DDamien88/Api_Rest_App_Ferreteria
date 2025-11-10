namespace FerreteriaAPI.Models
{
    /// <summary>
    /// Modelo de solicitud usado para enviar notificaciones push y guardar en base.
    /// </summary>
    public class NotificacionRequest
    {
        /// <summary>
        /// ID del usuario en tu base de datos.
        /// </summary>
        public int UsuarioId { get; set; }

        /// <summary>
        /// Token del dispositivo FCM (opcional, puede buscarse en la DB).
        /// </summary>
        public string? DeviceToken { get; set; }

        /// <summary>
        /// Título de la notificación.
        /// </summary>
        public string Titulo { get; set; } = string.Empty;

        /// <summary>
        /// Mensaje de la notificación.
        /// </summary>
        public string Mensaje { get; set; } = string.Empty;

        /// <summary>
        /// Datos adicionales para la app (clave/valor).
        /// </summary>
        public object? Data { get; set; }
    }
}
