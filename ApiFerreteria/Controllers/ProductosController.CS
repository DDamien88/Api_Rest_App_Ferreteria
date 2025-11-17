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
                // 1) Deserializar JSON del producto
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var nuevoProducto = System.Text.Json.JsonSerializer.Deserialize<Producto>(producto, options);

                if (nuevoProducto == null)
                    return BadRequest(new { message = "Datos de producto inválidos." });


                // 2) Validaciones Nombre / Código barras
                bool existeNombre = await _context.Productos
                    .AnyAsync(p => p.Nombre.ToLower() == nuevoProducto.Nombre.ToLower() && p.Estado);

                bool existeCodigo = await _context.Productos
                    .AnyAsync(p => p.CodigoBarras.ToLower() == nuevoProducto.CodigoBarras.ToLower() && p.Estado);

                if (existeNombre)
                    return Conflict(new { message = "Ya existe un producto con ese nombre." });

                if (existeCodigo)
                    return Conflict(new { message = "Ya existe un producto con ese código interno." });


                // 3) Guardar Imagen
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
                    {
                        await imagen.CopyToAsync(stream);
                    }

                    nuevoProducto.Imagen = $"/uploads/{fileName}";
                }


                // 4) Guardar en base
                nuevoProducto.Estado = true;
                nuevoProducto.Fecha_Creacion = DateTime.Now;

                _context.Productos.Add(nuevoProducto);
                await _context.SaveChangesAsync();



                // ============================================================
                // 5) ENVIAR NOTIFICACIÓN FCM + GUARDAR NOTIFICACIÓN
                // ============================================================

                var usuarios = await _context.Usuarios
                    .Where(u => !string.IsNullOrEmpty(u.TokenFirebase))
                    .ToListAsync();

                foreach (var u in usuarios)
                {
                    // Guardar notificación en DB
                    var notif = new Notificacion
                    {
                        UsuarioId = u.Id,
                        Titulo = "Nuevo producto agregado",
                        Mensaje = $"Se agregó: {nuevoProducto.Nombre}",
                        Fecha = DateTime.Now,
                        Leida = false
                    };

                    _context.Notificaciones.Add(notif);
                    await _context.SaveChangesAsync();

                    // Enviar FCM
                    await _fcmService.SendAsync(
                        u.TokenFirebase,
                        notif.Titulo,
                        notif.Mensaje
                    );
                }


                return Ok(new
                {
                    message = "Producto cargado, notificaciones guardadas y enviadas.",
                    producto = nuevoProducto
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = $"Error al cargar producto: {ex.Message}" });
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
                return BadRequest(new { message = "ID en URL no coincide con ID del producto." });

            var existing = await _context.Productos.FindAsync(id);
            if (existing == null)
                return NotFound(new { message = $"Producto ID {id} no encontrado." });

            // Actualizar campos
            existing.Nombre = prodObj.Nombre;
            existing.Descripcion = prodObj.Descripcion;
            existing.Categoria = prodObj.Categoria;
            existing.Precio = prodObj.Precio;
            existing.Stock = prodObj.Stock;
            existing.Proveedor = prodObj.Proveedor;
            existing.CodigoBarras = prodObj.CodigoBarras;
            existing.Estado = prodObj.Estado;

            // Imagen nueva opcional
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
            return Ok(existing);
        }




        // ============================================================
        // DELETE lógico: api/productos/baja/{id}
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

            return Ok(new { message = $"Producto ID {id} dado de baja correctamente." });
        }
    }
}
