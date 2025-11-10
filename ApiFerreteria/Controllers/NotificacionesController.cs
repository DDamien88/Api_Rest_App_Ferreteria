using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FerreteriaAPI.Models;
using FerreteriaAPI.Data;
using ApiFerreteria.Services;


namespace FerreteriaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NotificacionesController : ControllerBase
    {
        private readonly FerreteriaContext _context;
        private readonly HttpClient _httpClient;
    private readonly FcmService _fcmService;

public NotificacionesController(FerreteriaContext context, FcmService fcmService)
{
    _context = context;
    _fcmService = fcmService;
    _httpClient = new HttpClient();
}

[HttpPost("enviar")]
public async Task<IActionResult> Enviar([FromBody] NotificacionRequest request)
{
    var usuario = await _context.Usuarios.FindAsync(request.UsuarioId);
    if (usuario == null)
        return NotFound("Usuario no encontrado.");

    // Guardar en la base
    var notificacion = new Notificacion
    {
        UsuarioId = request.UsuarioId,
        Titulo = request.Titulo,
        Mensaje = request.Mensaje,
        Leida = false,
        Fecha = DateTime.Now
    };
    _context.Notificaciones.Add(notificacion);
    await _context.SaveChangesAsync();

    // Enviar push solo si el usuario tiene TokenFirebase
    var token = request.DeviceToken ?? usuario.TokenFirebase;
    if (!string.IsNullOrEmpty(token))
    {
        request.DeviceToken = token;
        await _fcmService.SendPushNotificationAsync(request);
    }

    return Ok(new { message = "Notificación guardada y enviada correctamente." });
}



        // ===============================================================
        // 🟢 2. GET /api/notificaciones/{usuarioId}
        // Lista todas las notificaciones del usuario
        // ===============================================================
        [HttpGet("{usuarioId}")]
        public async Task<IActionResult> GetByUsuario(int usuarioId)
        {
            var lista = await _context.Notificaciones
                .Where(n => n.UsuarioId == usuarioId)
                .OrderByDescending(n => n.Fecha)
                .ToListAsync();

            return Ok(lista);
        }

        // ===============================================================
        // 🟢 3. PUT /api/notificaciones/{id}/leida
        // Marca notificación como leída
        // ===============================================================
        [HttpPut("{id}/leida")]
        public async Task<IActionResult> MarcarLeida(int id)
        {
            var notificacion = await _context.Notificaciones.FindAsync(id);
            if (notificacion == null)
                return NotFound("Notificación no encontrada.");

            notificacion.Leida = true;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Notificación marcada como leída." });
        }

        // ===============================================================
        // 🔧 Función auxiliar para enviar a Firebase Cloud Messaging
        // ===============================================================
        private async Task EnviarPushFirebase(string token, string titulo, string mensaje)
        {
            var firebaseServerKey = "BJntTf-U4RLKwnlDaqCdhp_Vz6TsyY640OASI16zL-sxu5SOM-FC5FMSnt32uDyP_4phVHTbiVBTYN3jNXr4zFg"; // 🔥 reemplazá esto con tu clave del proyecto FCM
            var url = "https://fcm.googleapis.com/fcm/send";

            var data = new
            {
                to = token,
                notification = new
                {
                    title = titulo,
                    body = mensaje
                }
            };

            var json = JsonSerializer.Serialize(data);

            var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.TryAddWithoutValidation("Authorization", $"key={firebaseServerKey}");
            request.Headers.TryAddWithoutValidation("Content-Type", "application/json");
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            await _httpClient.SendAsync(request);
        }
    }
}
