using Microsoft.AspNetCore.Mvc;
using FerreteriaAPI.Data;
using FerreteriaAPI.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using ApiFerreteria.Services;

namespace FerreteriaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Dueño,encargado")]
    public class MovimientosController : ControllerBase
    {
        private readonly FerreteriaContext _context;
        private readonly FcmServiceV1 _fcmService;

        public MovimientosController(FerreteriaContext context, FcmServiceV1 fcmService)
        {
            _context = context;
            _fcmService = fcmService;
        }

        // POST: api/movimientos
        /*[HttpPost]
        public async Task<IActionResult> PostMovimiento([FromBody] MovimientoInventario movimiento)
        {
            // 1️⃣ Verificamos usuario del token
            var userIdClaim = User.FindFirstValue("id");
            if (userIdClaim == null || !int.TryParse(userIdClaim, out int usuarioId))
                return Unauthorized(new { message = "No se pudo identificar al usuario." });

            movimiento.Usuario_Id = usuarioId;

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 2️⃣ Validar que venga el código de barras
                if (string.IsNullOrWhiteSpace(movimiento.CodigoBarras))
                {
                    return BadRequest(new { message = "Debe especificar el código de barras del producto." });
                }

                // 3️⃣ Buscar producto por código de barras
                var producto = await _context.Productos
                    .FirstOrDefaultAsync(p => p.CodigoBarras == movimiento.CodigoBarras);

                if (producto == null || !producto.Estado)
                {
                    await transaction.RollbackAsync();
                    return NotFound(new { message = "Producto no encontrado o dado de baja." });
                }

                // 4️⃣ Asignar el ID del producto a la FK (para guardar correctamente)
                movimiento.Producto_Id = producto.Id;

                // 5️⃣ Calcular el cambio de stock
                string tipoLower = movimiento.Tipo.ToLower();
                int cambioStock = 0;

                if (tipoLower.Contains("entrada") || tipoLower.Contains("compra") || tipoLower.Contains("inventario"))
                {
                    cambioStock = movimiento.Cantidad;
                }
                else if (tipoLower.Contains("salida") || tipoLower.Contains("venta"))
                {
                    cambioStock = -movimiento.Cantidad;
                }
                else
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = "Tipo de movimiento no reconocido." });
                }

                // 6️⃣ Validar stock negativo (si aplica)
                if (cambioStock < 0 && producto.Stock + cambioStock < 0)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = $"Stock insuficiente. Stock actual: {producto.Stock}." });
                }

                // 7️⃣ Actualizar stock y registrar movimiento
                producto.Stock += cambioStock;
                movimiento.Fecha = DateTime.Now;

                // Guarda el movimiento
                _context.MovimientosInventario.Add(movimiento);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();



                return CreatedAtAction(nameof(GetMovimientos), new { id = movimiento.IdStock }, new
                {
                    message = "Movimiento registrado y stock actualizado con éxito.",
                    movimiento
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new
                {
                    message = "Ocurrió un error en el servidor al procesar la transacción.",
                    detalle = ex.Message,
                    inner = ex.InnerException?.Message
                });
            }
        }*/


        // POST: api/movimientos
        [HttpPost]
        public async Task<IActionResult> PostMovimiento([FromBody] MovimientoInventario movimiento)
        {
            // 1️⃣ Verificamos usuario del token
            var userIdClaim = User.FindFirstValue("id");
            if (userIdClaim == null || !int.TryParse(userIdClaim, out int usuarioId))
                return Unauthorized(new { message = "No se pudo identificar al usuario." });

            movimiento.Usuario_Id = usuarioId;

            // Traer usuario completo para nombre y apellido
            var usuarioMovimiento = await _context.Usuarios.FindAsync(usuarioId);
            if (usuarioMovimiento == null)
                return NotFound(new { message = "Usuario no encontrado." });

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 2️⃣ Validar código de barras
                if (string.IsNullOrWhiteSpace(movimiento.CodigoBarras))
                    return BadRequest(new { message = "Debe especificar el código de barras del producto." });

                // 3️⃣ Buscar producto
                var producto = await _context.Productos
                    .FirstOrDefaultAsync(p => p.CodigoBarras == movimiento.CodigoBarras);

                if (producto == null || !producto.Estado)
                {
                    await transaction.RollbackAsync();
                    return NotFound(new { message = "Producto no encontrado o dado de baja." });
                }

                // 4️⃣ Asignar FK producto
                movimiento.Producto_Id = producto.Id;

                // 5️⃣ Calcular cambio de stock
                string tipoLower = movimiento.Tipo.ToLower();
                int cambioStock = 0;

                if (tipoLower.Contains("entrada") || tipoLower.Contains("compra") || tipoLower.Contains("inventario"))
                    cambioStock = movimiento.Cantidad;
                else if (tipoLower.Contains("salida") || tipoLower.Contains("venta"))
                    cambioStock = -movimiento.Cantidad;
                else
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = "Tipo de movimiento no reconocido." });
                }

                // 6️⃣ Validar stock negativo
                if (cambioStock < 0 && producto.Stock + cambioStock < 0)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = $"Stock insuficiente. Stock actual: {producto.Stock}." });
                }

                // 7️⃣ Actualizar stock y registrar movimiento
                producto.Stock += cambioStock;
                movimiento.Fecha = DateTime.Now;

                _context.MovimientosInventario.Add(movimiento);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync(); // ✅ Confirmo movimiento y stock

                // ============================================================
                // 8️⃣ ENVIAR NOTIFICACIONES FCM + GUARDAR NOTIFICACIONES
                // ============================================================

                var usuarios = await _context.Usuarios
                    .Where(u => !string.IsNullOrEmpty(u.TokenFirebase))
                    .ToListAsync();

                var notificaciones = new List<Notificacion>();

                foreach (var u in usuarios)
                {
                    string mensajeNotif = $"{usuarioMovimiento.Nombre} {usuarioMovimiento.Apellido} " +
                                          $"agregó: {movimiento.Cantidad}, {movimiento.Producto.Nombre} {movimiento.Tipo.ToLower()}. " +
                                          $"Stock actual: {producto.Stock}. Fecha: {movimiento.Fecha:dd/MM/yyyy HH:mm}";

                    var notif = new Notificacion
                    {
                        UsuarioId = u.Id,
                        Titulo = "Nuevo movimiento de stock",
                        Mensaje = mensajeNotif,
                        Fecha = DateTime.Now,
                        Leida = false
                    };

                    notificaciones.Add(notif);

                    try
                    {
                        // ⚡ Enviar FCM sin romper la transacción principal
                        await _fcmService.SendAsync(u.TokenFirebase, notif.Titulo, notif.Mensaje);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error enviando FCM a {u.Id}: {ex.Message}");
                    }
                }

                // Guardar todas las notificaciones en batch
                _context.Notificaciones.AddRange(notificaciones);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Movimiento registrado, stock actualizado, notificaciones guardadas y enviadas.",
                    movimiento
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new
                {
                    message = "Ocurrió un error en el servidor al procesar la transacción.",
                    detalle = ex.Message,
                    inner = ex.InnerException?.Message
                });
            }
        }



        // GET: api/movimientos
        [HttpGet]
        [Authorize(Roles = "Dueño,encargado")]
        public async Task<ActionResult<IEnumerable<MovimientoInventario>>> GetMovimientos()
        {
            return await _context.MovimientosInventario
                .Include(m => m.Producto)
                .Include(m => m.Usuario)
                .OrderByDescending(m => m.Fecha)
                .Take(500)
                .ToListAsync();
        }

        // GET: api/movimientos/producto/{codigoBarras}
        [HttpGet("producto/{codigoBarras}")]
        [Authorize(Roles = "Dueño,encargado")]
        public async Task<ActionResult<IEnumerable<MovimientoInventario>>> GetMovimientosByProducto(string codigoBarras)
        {
            var producto = await _context.Productos.FirstOrDefaultAsync(p => p.CodigoBarras == codigoBarras);

            if (producto == null)
                return NotFound(new { message = $"No se encontró ningún producto con código {codigoBarras}." });

            var movimientos = await _context.MovimientosInventario
                .Where(m => m.Producto_Id == producto.Id)
                .Include(m => m.Usuario)
                .OrderByDescending(m => m.Fecha)
                .ToListAsync();

            if (!movimientos.Any())
                return NotFound(new { message = $"No se encontraron movimientos para el producto con código {codigoBarras}." });

            return movimientos;
        }


    }
}
