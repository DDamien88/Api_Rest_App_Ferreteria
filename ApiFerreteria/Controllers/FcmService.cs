using FerreteriaAPI.Models;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Http;
using Google.Apis.Services;
using Google.Apis.Util;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ApiFerreteria.Services
{
    public class FcmService
    {
        private readonly string _projectId;
        private readonly GoogleCredential _credential;
        private readonly HttpClient _httpClient;

        public FcmService(IConfiguration config)
        {
            _projectId = config["Firebase:ProjectId"];

            // Carga el service-account.json
            _credential = GoogleCredential
                .FromFile("firebase-service-account.json")
                .CreateScoped("https://www.googleapis.com/auth/firebase.messaging");

            _httpClient = new HttpClient();
        }

        public async Task SendPushNotificationAsync(NotificacionRequest request)
        {
            // 1 -> obtenemos token de acceso
            var token = await _credential.UnderlyingCredential.GetAccessTokenForRequestAsync();

            // 2 -> armamos mensaje
            var payload = new
            {
                message = new
                {
                    token = request.DeviceToken,
                    notification = new
                    {
                        title = request.Titulo,
                        body = request.Mensaje
                    }
                }
            };

            var json = JsonSerializer.Serialize(payload);

            // 3 -> endpoint de Firebase v1
            var url = $"https://fcm.googleapis.com/v1/projects/{_projectId}/messages:send";

            var httpReq = new HttpRequestMessage(HttpMethod.Post, url);
            httpReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            httpReq.Content = new StringContent(json, Encoding.UTF8, "application/json");

            await _httpClient.SendAsync(httpReq);
        }
    }
}
