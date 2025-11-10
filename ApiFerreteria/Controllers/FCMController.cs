using FerreteriaAPI.Data;
using FerreteriaAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace FerreteriaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // Aseguramos que solo usuarios logueados puedan registrar tokens
    public class FCMController : ControllerBase
    {
        private readonly FerreteriaContext _context;

        public FCMController(FerreteriaContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Registra o actualiza el token FCM del dispositivo actual.
        /// La aplicación móvil debe llamar a este endpoint al inicio de sesión y cuando el token se actualice.
        /// </summary>
        /// <param name="token">El token FCM generado por Firebase en el dispositivo móvil.</param>
        /// <returns>Estado 204 si es exitoso.</returns>
        [HttpPost("register/{token}")]
        public async Task<IActionResult> RegisterToken(string token)
        {
            // Obtener el ID del usuario de las claims del token JWT
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized(new { message = "Token de usuario inválido." });
            }

            // 1. Intentar encontrar un registro existente para este token (para actualización)
            var existingToken = await _context.UsuariosFCM
                .FirstOrDefaultAsync(t => t.Token == token);

            if (existingToken != null)
            {
                // El token ya existe, solo actualizamos la fecha de registro
                existingToken.FechaRegistro = DateTime.Now;
                _context.Entry(existingToken).State = EntityState.Modified;
            }
            else
            {
                // 2. Crear un nuevo registro
                var newToken = new UsuarioFCMToken
                {
                    UsuarioId = userId,
                    Token = token,
                    FechaRegistro = DateTime.Now
                };
                _context.UsuariosFCM.Add(newToken);
            }

            try
            {
                await _context.SaveChangesAsync();
                return NoContent(); // 204 Success
            }
            catch (Exception ex)
            {
                // En caso de error de DB
                return StatusCode(500, new { message = "Error al registrar el token FCM.", error = ex.Message });
            }
        }

        /// <summary>
        /// Elimina un token cuando el usuario cierra sesión en el dispositivo.
        /// </summary>
        [HttpDelete("unregister/{token}")]
        public async Task<IActionResult> UnregisterToken(string token)
        {
            var tokenToRemove = await _context.UsuariosFCM
            .FirstOrDefaultAsync(t => t.Token == token);

            if (tokenToRemove == null)
            {
                return NotFound(new { message = "Token no encontrado." });
            }

            _context.UsuariosFCM.Remove(tokenToRemove);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
