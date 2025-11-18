using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FerreteriaAPI.Data;
using FerreteriaAPI.Models;
using System.Text.Json;
using Newtonsoft.Json;
using ApiFerreteria.Services;

namespace FerreteriaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductosController : ControllerBase
    {
        private readonly FerreteriaContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly FcmServiceV1 _fcmService;

        public ProductosController(FerreteriaContext context, IWebHostEnvironment env, FcmServiceV1 fcmService)
        {
            _context = context;
            _env = env;
            _fcmService = fcmService;
        }

        // ============================================================
        // Helper: Obtener ID del usuario desde el token
        // ============================================================
        private int ObtenerUsuarioId()
        {
            return int.Parse(User.Claims.First(c => c.Type == "id").Value);
        }

        // ============================================================
        //  Notificación SOLO al usuario que ejecuta la acción
        // ============================================================
        private async Task EnviarNotificacionAUsuario(int usuarioId, string titulo, string mensaje)
        {
            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId);
            if (usuario == null)
                return;

            var notificacion = new Notificacion
            {
                UsuarioId = usuarioId,
                Titulo = titulo,
                Mensaje = mensaje,
                Fecha = DateTime.Now,
                Leida = false
            };

            _context.Notificaciones.Add(notificacion);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(usuario.TokenFirebase))
            {
                await _fcmService.SendAsync(usuario.TokenFirebase, titulo, mensaje);
            }
        }

        // ============================================================
        // GET: api/productos -> Lista productos activos
        // ============================================================
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Producto>>> GetProductos()
        {
            return await _context.Productos
                .Where(p => p.Estado)
                .ToListAsync();
        }

        // ============================================================
        // POST: api/productos/cargar -> Crear Producto
        // ============================================================
        [Authorize(Roles = "Dueño,encargado")]
        [HttpPost("cargar")]
        public async Task<IActionResult> CargarProducto(
            [FromForm] IFormFile? imagen,
            [FromForm] string producto)
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var nuevoProducto = System.Text.Json.JsonSerializer.Deserialize<Producto>(producto, options);

                if (nuevoProducto == null)
                    return BadRequest(new { message = "Datos de producto inválidos." });

                bool existeNombre = await _context.Productos
                    .AnyAsync(p => p.Nombre.ToLower() == nuevoProducto.Nombre.ToLower() && p.Estado);

                bool existeCodigo = await _context.Productos
                    .AnyAsync(p => p.CodigoBarras.ToLower() == nuevoProducto.CodigoBarras.ToLower() && p.Estado);

                if (existeNombre)
                    return Conflict(new { message = "Ya existe un producto con ese nombre." });

                if (existeCodigo)
                    return Conflict(new { message = "Ya existe un producto con ese código interno." });

                // Imagen
                if (imagen != null && imagen.Length > 0)
                {
                    var uploads = Path.Combine(
                        _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"),
                        "uploads"
                    );

                    if (!Directory.Exists(uploads))
                        Directory.CreateDirectory(uploads);

                    var fileName = $"{Guid.NewGuid()}_{imagen.FileName}";
                    var filePath = Path.Combine(uploads, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await imagen.CopyToAsync(stream);

                    nuevoProducto.Imagen = $"/uploads/{fileName}";
                }

                nuevoProducto.Estado = true;
                nuevoProducto.Fecha_Creacion = DateTime.Now;

                _context.Productos.Add(nuevoProducto);
                await _context.SaveChangesAsync();

                // 🔥 Notificación SOLO al usuario que hizo la acción
                int usuarioId = ObtenerUsuarioId();
                await EnviarNotificacionAUsuario(
                    usuarioId,
                    "Nuevo producto agregado",
                    $"Se agregó: {nuevoProducto.Nombre}"
                );

                return CreatedAtAction(nameof(GetProductos), new { id = nuevoProducto.Id }, nuevoProducto);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ============================================================
        // PUT: api/productos/{id} -> Actualizar producto
        // ============================================================
        [Authorize(Roles = "Dueño,encargado")]
        [HttpPut("{id}")]
        public async Task<IActionResult> PutProducto(
            int id,
            [FromForm] string producto,
            IFormFile? imagen)
        {
            if (string.IsNullOrEmpty(producto))
                return BadRequest(new { message = "Datos del producto vacíos." });

            var prodObj = JsonConvert.DeserializeObject<Producto>(producto);

            if (prodObj == null)
                return BadRequest(new { message = "Producto inválido." });

            if (id != prodObj.Id)
                return BadRequest(new { message = "ID no coincide." });

            var existing = await _context.Productos.FindAsync(id);
            if (existing == null)
                return NotFound(new { message = $"Producto ID {id} no encontrado." });

            existing.Nombre = prodObj.Nombre;
            existing.Descripcion = prodObj.Descripcion;
            existing.Categoria = prodObj.Categoria;
            existing.Precio = prodObj.Precio;
            existing.Stock = prodObj.Stock;
            existing.Proveedor = prodObj.Proveedor;
            existing.CodigoBarras = prodObj.CodigoBarras;
            existing.Estado = prodObj.Estado;

            if (imagen != null && imagen.Length > 0)
            {
                var uploads = Path.Combine(_env.WebRootPath, "uploads");

                if (!Directory.Exists(uploads))
                    Directory.CreateDirectory(uploads);

                var fileName = $"{Guid.NewGuid()}_{imagen.FileName}";
                var filePath = Path.Combine(uploads, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                    await imagen.CopyToAsync(stream);

                existing.Imagen = $"/uploads/{fileName}";
            }

            await _context.SaveChangesAsync();

            int usuarioId = ObtenerUsuarioId();
            await EnviarNotificacionAUsuario(
                usuarioId,
                "Producto actualizado",
                $"Se modificó: {existing.Nombre}"
            );

            return Ok(new
            {
                message = "Producto actualizado.",
                producto = existing
            });
        }

        // ============================================================
        // Baja lógica
        // ============================================================
        [Authorize(Roles = "Dueño,encargado")]
        [HttpPut("baja/{id}")]
        public async Task<IActionResult> BajaLogica(int id)
        {
            var producto = await _context.Productos.FindAsync(id);

            if (producto == null)
                return NotFound(new { message = $"Producto ID {id} no encontrado." });

            producto.Estado = false;
            await _context.SaveChangesAsync();

            int usuarioId = ObtenerUsuarioId();
            await EnviarNotificacionAUsuario(
                usuarioId,
                "Producto dado de baja",
                $"El producto '{producto.Nombre}' fue deshabilitado."
            );

            return Ok(new { message = $"Producto ID {id} dado de baja correctamente." });
        }
    }
}
