using Microsoft.AspNetCore.Mvc;
using FerreteriaAPI.Data;
using FerreteriaAPI.Models;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;
using BCrypt.Net;
using Microsoft.AspNetCore.Authorization;
using ApiFerreteria.Models;
using System.Security.Cryptography;

namespace FerreteriaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsuariosController : ControllerBase
    {
        private readonly FerreteriaContext _context;
        private readonly IConfiguration _config;

        public UsuariosController(FerreteriaContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        [HttpPost("register")]
        [Authorize(Roles = "Dueño")]
        public async Task<IActionResult> Register([FromBody] Usuario usuario)
        {
            if (await _context.Usuarios.AnyAsync(u => u.Email == usuario.Email))
                return BadRequest(new { message = "El email ya está registrado" });

            if (string.IsNullOrEmpty(usuario.Rol))
                usuario.Rol = "Encargado";

            usuario.Password = BCrypt.Net.BCrypt.HashPassword(usuario.Password);
            usuario.Fecha_Creacion = DateTime.Now;
            usuario.Estado = true;

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Usuario registrado correctamente" });
        }


        [HttpPost("login")]
        public async Task<IActionResult> Login([FromForm] string Usuario, [FromForm] string Clave)
        {
            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == Usuario);
            if (usuario == null)
                return Unauthorized("Usuario no encontrado.");

            bool passwordValida = BCrypt.Net.BCrypt.Verify(Clave, usuario.Password);
            if (!passwordValida)
                return Unauthorized("Contraseña incorrecta.");

            var token = GenerateJwtToken(usuario);

            return Ok(new
            {
                token = token,
                rol = usuario.Rol,
                nombre = usuario.Nombre,
                apellido = usuario.Apellido,
                usuarioId = usuario.Id
            });
        }




        private string GenerateJwtToken(Usuario user)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"] ?? throw new ArgumentNullException("Jwt:Key no configurada en appsettings.json")));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
{
    new Claim(JwtRegisteredClaimNames.Sub, user.Email),
    new Claim(ClaimTypes.Email, user.Email),
    new Claim("id", user.Id.ToString()),
    new Claim(ClaimTypes.Role, user.Rol)
};


            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddHours(4),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        // ✅ GET: api/Usuarios
        [HttpGet]
        [Authorize]
        public IActionResult GetPerfil()
        {
            try
            {
                // Busca por ClaimTypes.Email (que ahora está en el token)
                var email = User.FindFirst(ClaimTypes.Email)?.Value
                            ?? User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

                if (email == null)
                    return Unauthorized("Token inválido o sin email.");

                var usuario = _context.Usuarios.FirstOrDefault(u => u.Email == email);

                if (usuario == null)
                    return NotFound("Usuario no encontrado.");

                usuario.Password = null;

                return Ok(usuario);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }



        [HttpPut("perfil")]
        [Authorize]
        public async Task<IActionResult> ActualizarPerfil([FromBody] UsuarioUpdateDto usuarioDto)
        {
            var email = User.FindFirst(ClaimTypes.Email)?.Value;
            if (email == null)
                return Unauthorized("Token inválido o sin email.");

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == email);
            if (usuario == null)
                return NotFound("Usuario no encontrado.");

            // Actualizar campos
            usuario.Nombre = usuarioDto.Nombre;
            usuario.Apellido = usuarioDto.Apellido;
            usuario.Email = usuarioDto.Email;
            usuario.Dni = usuarioDto.Dni;
            usuario.Telefono = usuarioDto.Telefono;
            //usuario.Rol = usuarioDto.Rol;

            // Solo actualizar contraseña si no es null
            if (!string.IsNullOrEmpty(usuarioDto.Password))
            {
                usuario.Password = BCrypt.Net.BCrypt.HashPassword(usuarioDto.Password);
            }

            await _context.SaveChangesAsync();
            usuario.Password = null; // no devolver contraseña

            return Ok(usuario);
        }



        [Authorize]
        [HttpPut("cambiarPassword")]
        public async Task<IActionResult> CambiarPassword([FromBody] CambiarPasswordRequest request)
        {
            var email = User.FindFirst(ClaimTypes.Email)?.Value
                     ?? User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            if (string.IsNullOrEmpty(email))
                return BadRequest(new { message = "Usuario no autenticado" });

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == email);
            if (usuario == null)
                return NotFound(new { message = "Usuario no encontrado" });

            if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, usuario.Password))
                return BadRequest(new { message = "Contraseña actual incorrecta" });

            usuario.Password = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Contraseña actualizada correctamente" });
        }



        // POST: api/usuarios/email
        [HttpPost("email")]
        public async Task<IActionResult> ResetPassword([FromForm] string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return Content("El email es requerido.", "text/plain");

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Email == email);

            if (usuario == null)
                return Content("No existe un usuario con ese email.", "text/plain");

            // Contraseña fija
            string nuevaPass = "1234";

            // 🔥 ESTA LÍNEA ES EL PROBLEMA
            // usuario.Password = HashPassword(nuevaPass);

            // ✅ REEMPLAZAR POR ESTO (BCrypt)
            usuario.Password = BCrypt.Net.BCrypt.HashPassword(nuevaPass);

            await _context.SaveChangesAsync();

            return Content("OK", "text/plain");
        }


    }
}