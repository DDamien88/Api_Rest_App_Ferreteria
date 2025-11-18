using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FerreteriaAPI.Data;
using FerreteriaAPI.Models;
using ApiFerreteria.Services;
using FerreteriaAPI.DTOs;
using Microsoft.AspNetCore.Authorization;

namespace FerreteriaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificacionesController : ControllerBase
    {
        private readonly FerreteriaContext _context;
        private readonly FcmServiceV1 _fcmService;

        public NotificacionesController(FerreteriaContext context, FcmServiceV1 fcmService)
        {
            _context = context;
            _fcmService = fcmService;
        }

        /// Guarda o actualiza el token FCM de un usuario.
        /// Usado por la aplicación móvil al inicio de sesión o al generarse un nuevo token.
        /// Endpoint: POST api/notificaciones/enviar-token
        /// </summary>
        [HttpPost("enviar-token")]
        public async Task<IActionResult> EnviarToken([FromBody] TokenRequest request)
        {
            // Busca al usuario por el ID proporcionado en el cuerpo de la solicitud
            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Id == request.UsuarioId);

            if (usuario == null)
            {
                return NotFound($"Usuario con ID {request.UsuarioId} no encontrado.");
            }

            // Actualiza el campo TokenFirebase con el nuevo token del dispositivo
            usuario.TokenFirebase = request.DeviceToken;

            // Guarda los cambios en la base de datos
            await _context.SaveChangesAsync();

            return Ok(new { message = "Token FCM del usuario actualizado correctamente." });
        }

        [HttpPost("enviar")]
        public async Task<IActionResult> Enviar([FromBody] NotificacionRequest request)
        {
            var usuario = await _context.Usuarios.FindAsync(request.UsuarioId);
            if (usuario == null)
                return NotFound("Usuario no encontrado.");

            // Guardar notificación en base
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

            // Obtener token
            var token = request.DeviceToken ?? usuario.TokenFirebase;
            if (string.IsNullOrEmpty(token))
                return Ok(new { message = "Notificación guardada pero el usuario no tiene token FCM." });

            // ⬅️ Enviar con FCM HTTP v1
            await _fcmService.SendAsync(token, request.Titulo, request.Mensaje);

            return Ok(new { message = "Notificación guardada y enviada correctamente." });
        }

        [HttpGet("{usuarioId}")]
        public async Task<IActionResult> GetByUsuario(int usuarioId)
        {
            var lista = await _context.Notificaciones
                .Include(n => n.Usuario)  // ⬅️ IMPORTANTE
                .Where(n => n.UsuarioId == usuarioId)
                .OrderByDescending(n => n.Fecha)
                .Select(n => new NotificacionDTO
                {
                    Id = n.Id,
                    Titulo = n.Titulo,
                    Mensaje = n.Mensaje,
                    Fecha = n.Fecha.ToString("yyyy-MM-dd HH:mm:ss"),
                    Leida = n.Leida,
                    UsuarioId = n.UsuarioId,
                    UsuarioNombre = n.Usuario.Nombre,
                    UsuarioApellido = n.Usuario.Apellido
                })
                .ToListAsync();

            return Ok(lista);
        }


        [HttpGet]
        [Authorize(Roles = "Dueño")]
        public async Task<IActionResult> GetAll()
        {
            var lista = await _context.Notificaciones
                .Include(n => n.Usuario) // ⬅️ Para traer nombres y apellidos
                .OrderByDescending(n => n.Fecha)
                .Select(n => new NotificacionDTO
                {
                    Id = n.Id,
                    Titulo = n.Titulo,
                    Mensaje = n.Mensaje,
                    Fecha = n.Fecha.ToString("yyyy-MM-dd HH:mm:ss"),
                    Leida = n.Leida,
                    UsuarioId = n.UsuarioId,
                    UsuarioNombre = n.Usuario.Nombre,
                    UsuarioApellido = n.Usuario.Apellido
                })
                .ToListAsync();

            return Ok(lista);
        }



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
    }
}
