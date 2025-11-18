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
            int usuarioId = ObtenerUsuarioId();

            movimiento.Usuario_Id = usuarioId;

            var usuarioMovimiento = await _context.Usuarios.FindAsync(usuarioId);

            if (usuarioMovimiento == null)
                return NotFound(new { message = "Usuario no encontrado." });

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Validando producto
                if (string.IsNullOrWhiteSpace(movimiento.CodigoBarras))
                    return BadRequest(new { message = "Debe especificar el código de barras del producto." });

                var producto = await _context.Productos
                    .FirstOrDefaultAsync(p => p.CodigoBarras == movimiento.CodigoBarras);

                if (producto == null || !producto.Estado)
                    return NotFound(new { message = "Producto no encontrado o dado de baja." });

                movimiento.Producto_Id = producto.Id;

                // Calcular stock
                int cambioStock;
                string tipoLower = movimiento.Tipo.ToLower();

                bool esAjusteInventario =
                    tipoLower.Contains("inventario") ||
                    tipoLower.Contains("ajuste");

                if (esAjusteInventario)
                {
                    // Reemplazar stock directamente
                    producto.Stock = movimiento.Cantidad;
                    cambioStock = 0;
                }
                else
                {
                    cambioStock = tipoLower switch
                    {
                        var s when s.Contains("entrada") || s.Contains("compra") => movimiento.Cantidad,
                        var s when s.Contains("salida") || s.Contains("venta") => -movimiento.Cantidad,
                        _ => throw new Exception("Tipo de movimiento no reconocido.")
                    };

                    if (producto.Stock + cambioStock < 0)
                        return BadRequest(new { message = $"Stock insuficiente. Stock actual: {producto.Stock}." });

                    producto.Stock += cambioStock;
                }

                movimiento.Fecha = DateTime.Now;


                _context.MovimientosInventario.Add(movimiento);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                // ➜ Notificar SOLO al usuario que ejecutó la acción
                string mensajeNotificacion =
                    $"{usuarioMovimiento.Nombre} {usuarioMovimiento.Apellido} realizó un movimiento: " +
                    $"{movimiento.Cantidad} x {producto.Nombre} ({movimiento.Tipo}). Stock actual: {producto.Stock}.";

                await EnviarNotificacionAUsuario(usuarioId, "Movimiento registrado", mensajeNotificacion);

                return Ok(new
                {
                    message = "Movimiento registrado y stock actualizado.",
                    movimiento
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new
                {
                    message = "Error en la transacción.",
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
                return NotFound(new { message = $"No existe producto con código {codigoBarras}." });

            var movimientos = await _context.MovimientosInventario
                .Where(m => m.Producto_Id == producto.Id)
                .Include(m => m.Usuario)
                .OrderByDescending(m => m.Fecha)
                .ToListAsync();

            if (!movimientos.Any())
                return NotFound(new { message = "No hay movimientos registrados para este producto." });

            return movimientos;
        }



    }
}
