using Google.Apis.Auth.OAuth2;
using Google.Apis.FirebaseCloudMessaging.v1;
using Google.Apis.FirebaseCloudMessaging.v1.Data;
using Google.Apis.Services;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ApiFerreteria.Services
{
    public class FcmServiceV1
    {
        private readonly FirebaseCloudMessagingService _fcmService;
        private readonly string _projectId;
        public FcmServiceV1(IConfiguration config)
        {
            string credentialsPath = config["Fcm:ServiceAccountPath"]
                ?? throw new Exception("Fcm:ServiceAccountPath no configurado");

            GoogleCredential credential = GoogleCredential
                .FromFile(credentialsPath)
                .CreateScoped(FirebaseCloudMessagingService.Scope.FirebaseMessaging);

            _projectId = config["Fcm:ProjectId"]
                ?? throw new Exception("Fcm:ProjectId no configurado");

            _fcmService = new FirebaseCloudMessagingService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential
            });
        }

        // 🟢 Se añade el parámetro Dictionary<string, string> data
        public async Task SendAsync(
            string token, 
            string title, 
            string body, 
            Dictionary<string, string> data = null)
        {
            try
            {
                Console.WriteLine("== Enviando notificación FCM ==");
                Console.WriteLine($"Token: {token}");
                Console.WriteLine($"Título: {title}");
                Console.WriteLine($"Mensaje: {body}");

                var message = new Message
                {
                    Token = token,
                    Notification = new Notification
                    {
                        Title = title,
                        Body = body
                    },
                    // 🟢 Se asigna la carga de datos personalizada aquí
                    Data = data 
                };

                var request = new SendMessageRequest
                {
                    Message = message,
                    ValidateOnly = false
                };

                // 🔴 CORRECCIÓN: El parámetro 'parent' debe ser solo projects/{_projectId}
                // Sin incluir /messages:send
                var result = await _fcmService.Projects.Messages
                    .Send(request, $"projects/{_projectId}")
                    .ExecuteAsync();

                Console.WriteLine("== FCM enviado correctamente ==");
                Console.WriteLine($"Nombre del mensaje: {result.Name}");
            }
            catch (Google.GoogleApiException ex)
            {
                Console.WriteLine("⚠️ ERROR EN FCM (GoogleApiException)");
                // Logging de errores...
                throw; 
            }
            catch (Exception ex)
            {
                Console.WriteLine("⚠️ ERROR GENERAL EN FCM");
                // Logging de errores...
                throw;
            }
        }
    }
}