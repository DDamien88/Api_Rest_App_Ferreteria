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
        // GET: api/productos
        // (Leer) Permite a cualquier usuario ver los productos activos
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Producto>>> GetProductos()
        {
            // Solo devolvemos los productos que están Activo = true
            return await _context.Productos
                .Where(p => p.Estado)
                .ToListAsync();
        }

        [Authorize(Roles = "Dueño,encargado")]
        [HttpPost("cargar")]
        public async Task<IActionResult> CargarProducto([FromForm] IFormFile imagen, [FromForm] string producto)
        {
            try
            {
                // 1️⃣ Deserializar JSON
                //var nuevoProducto = System.Text.Json.JsonSerializer.Deserialize<Producto>(producto);

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                var nuevoProducto = System.Text.Json.JsonSerializer.Deserialize<Producto>(producto, options);

                if (nuevoProducto == null)
                    return BadRequest(new { message = "Datos de producto inválidos." });

                // 2️⃣ Validar nombre único (ignora mayúsculas)
                bool existe = await _context.Productos
                    .AnyAsync(p => p.Nombre.ToLower() == nuevoProducto.Nombre.ToLower() && p.Estado);

                // Validar CodigoBarras unicidad (ignora mayúsculas)
                bool existeDos = await _context.Productos
                    .AnyAsync(p => p.CodigoBarras.ToLower() == nuevoProducto.CodigoBarras.ToLower() && p.Estado);


                if (existe)
                {
                    return Conflict(new { message = "Ya existe un producto con ese nombre." });
                }

                if (existeDos)
                {
                    return Conflict(new { message = "Ya existe un producto con ese codigo interno." });
                }

                // 3️⃣ Guardar imagen
                if (imagen != null && imagen.Length > 0)
                {
                    var uploadsPath = Path.Combine(_env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), "uploads");
                    if (!Directory.Exists(uploadsPath))
                        Directory.CreateDirectory(uploadsPath);

                    var fileName = $"{Guid.NewGuid()}_{imagen.FileName}";
                    var filePath = Path.Combine(uploadsPath, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await imagen.CopyToAsync(stream);
                    }
                    nuevoProducto.Imagen = $"/uploads/{fileName}";
                }

                // 4️⃣ Guardar en base
                nuevoProducto.Estado = true;
                nuevoProducto.Fecha_Creacion = DateTime.Now;

                _context.Productos.Add(nuevoProducto);
                await _context.SaveChangesAsync();

                // 🔥 Enviar notificación FCM
                var usuarios = await _context.Usuarios
                                             .Where(u => !string.IsNullOrEmpty(u.TokenFirebase))
                                             .ToListAsync();

                foreach (var u in usuarios)
                {
                    await _fcmService.SendAsync(
                        u.TokenFirebase,
                        "Nuevo producto agregado",
                        $"Se agregó: {nuevoProducto.Nombre}"
                    );
                }

                return Ok(new { message = "Producto cargado y notificación enviada.", producto = nuevoProducto });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = $"Error al cargar producto: {ex.Message}" });
            }
        }




        // PUT: api/productos/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Dueño,encargado")]
        public async Task<IActionResult> PutProducto(
    int id,
    [FromForm] string producto, // JSON del producto como string
    IFormFile? imagen)
        {
            if (string.IsNullOrEmpty(producto))
                return BadRequest(new { message = "Datos del producto vacíos." });

            var productoObj = JsonConvert.DeserializeObject<Producto>(producto);

            if (id != productoObj.Id)
                return BadRequest(new { message = "El ID del producto en la URL no coincide con el ID en el cuerpo." });

            var existingProduct = await _context.Productos.FindAsync(id);
            if (existingProduct == null)
                return NotFound(new { message = $"Producto con ID {id} no encontrado." });

            // Actualizar datos
            existingProduct.Nombre = productoObj.Nombre;
            existingProduct.Descripcion = productoObj.Descripcion;
            existingProduct.Categoria = productoObj.Categoria;
            existingProduct.Precio = productoObj.Precio;
            existingProduct.Stock = productoObj.Stock;
            existingProduct.Proveedor = productoObj.Proveedor;
            existingProduct.CodigoBarras = productoObj.CodigoBarras;
            existingProduct.Estado = productoObj.Estado;

            // Si hay imagen nueva, reemplazarla
            if (imagen != null && imagen.Length > 0)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(imagen.FileName)}";
                var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", fileName);
                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await imagen.CopyToAsync(stream);
                }
                existingProduct.Imagen = $"/Uploads/{fileName}";
            }

            await _context.SaveChangesAsync();

            return Ok(existingProduct);
        }







        // DELETE: api/productos/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Dueño,encargado")]
        public async Task<IActionResult> DeleteProducto(int id)
        {
            var producto = await _context.Productos.FindAsync(id);
            if (producto == null)
            {
                return NotFound(new { message = $"Producto con ID {id} no encontrado." });
            }


            producto.Estado = false;

            _context.Entry(producto).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Producto con ID {id} dado de baja lógicamente (Activo = false)." });
        }
    }
}
