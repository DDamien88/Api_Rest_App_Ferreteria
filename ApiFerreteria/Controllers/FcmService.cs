using FerreteriaAPI.Models;
using Microsoft.Extensions.Configuration;
using System.Text;
using System.Text.Json;

namespace ApiFerreteria.Services
{
    // Esta clase maneja la comunicación con el API de Firebase Cloud Messaging (FCM).
    public class FcmService
    {
        private readonly HttpClient _httpClient;
        private readonly string _serverKey;
        private readonly string _senderId; 
        private const string FcmUrl = "https://fcm.googleapis.com/fcm/send";

        public FcmService(IConfiguration configuration)
        {
            _serverKey = configuration["FCM:ServerKey"] 
                ?? throw new ArgumentNullException("FCM:ServerKey", "La clave del servidor FCM no está configurada.");
            _senderId = configuration["FCM:SenderId"]
                ?? throw new ArgumentNullException("FCM:SenderId", "El Sender ID de FCM no está configurado.");
            
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", $"key={_serverKey}");
            _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Sender", $"id={_senderId}");
        }

        /// <summary>
        /// Envía una notificación push al token de dispositivo especificado.
        /// </summary>
        /// <param name="request">Contiene el token, título y mensaje.</param>
        public async Task<bool> SendPushNotificationAsync(NotificacionRequest request)
        {
            if (string.IsNullOrEmpty(request.DeviceToken))
            {
                Console.WriteLine("Advertencia: No se proporcionó DeviceToken para FCM.");
                return false;
            }

            // Cuerpo del JSON que espera FCM
            var message = new
            {
                to = request.DeviceToken,
                notification = new
                {
                    title = request.Titulo,
                    body = request.Mensaje,
                    sound = "default"
                },
                // Si la app está en segundo plano, se usa 'data' para el manejo en el código Android
                data = request.Data ?? new Dictionary<string, string>
                {
                    { "action", "general" }
                }
            };

            var jsonPayload = JsonSerializer.Serialize(message);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync(FcmUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine("Notificación FCM enviada con éxito.");
                    return true;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Error al enviar FCM. Estado: {response.StatusCode}. Respuesta: {errorContent}");
                    // Aquí se puede añadir lógica para deshabilitar tokens inválidos
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Excepción al enviar FCM: {ex.Message}");
                return false;
            }
        }
    }
}
