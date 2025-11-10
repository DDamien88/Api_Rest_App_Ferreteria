using Microsoft.AspNetCore.Mvc;
using FerreteriaAPI.Data;
using FerreteriaAPI.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace FerreteriaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Dueño, encargado")]
    public class MovimientosController : ControllerBase
    {
        private readonly FerreteriaContext _context;

        public MovimientosController(FerreteriaContext context)
        {
            _context = context;
        }

        // POST: api/movimientos
        /// <summary>
        /// Registra un nuevo movimiento de inventario y actualiza el stock del producto.
        /// Este proceso se maneja como una transacción para garantizar la atomicidad.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> PostMovimiento(MovimientoInventario movimiento)
        {
            // 1. Obtener el ID del usuario del token JWT (quién realiza la acción)
            var userIdClaim = User.FindFirstValue("id");
            if (userIdClaim == null || !int.TryParse(userIdClaim, out int usuarioId))
            {
                return Unauthorized(new { message = "No se pudo identificar al usuario que realiza la acción." });
            }
            movimiento.Usuario_Id = usuarioId;

            // Iniciamos la transacción de la base de datos
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 2. Buscar el producto y bloquearlo (si el proveedor de DB lo permite) o asegurar el aislamiento
                var producto = await _context.Productos
                    .Where(p => p.Id == movimiento.Producto_Id)
                    .FirstOrDefaultAsync();

                if (producto == null || !producto.Estado)
                {
                    await transaction.RollbackAsync();
                    return NotFound(new { message = "Producto no encontrado o dado de baja." });
                }

                // 3. Determinar el impacto del stock
                string tipoLower = movimiento.Tipo.ToLower();
                int cambioStock = 0;

                if (tipoLower.Contains("entrada") || tipoLower.Contains("compra") || tipoLower.Contains("ajuste positivo"))
                {
                    // Es una entrada de stock
                    cambioStock = movimiento.Cantidad;
                }
                else if (tipoLower.Contains("salida") || tipoLower.Contains("venta") || tipoLower.Contains("ajuste negativo"))
                {
                    // Es una salida de stock
                    cambioStock = -movimiento.Cantidad;
                }
                else
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = "Tipo de movimiento no reconocido. Debe contener 'entrada', 'salida', 'compra', 'venta' o 'ajuste'." });
                }

                // 4. Validar stock después del movimiento (solo para salidas)
                if (cambioStock < 0 && producto.Stock + cambioStock < 0)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = $"Stock insuficiente. El stock actual es {producto.Stock}, y la salida solicitada es {movimiento.Cantidad}." });
                }

                // 5. Actualizar el stock del producto
                producto.Stock += cambioStock;

                // 6. Registrar el movimiento de inventario
                movimiento.Fecha = DateTime.Now; // Establecer fecha precisa
                _context.MovimientosInventario.Add(movimiento);

                // Guardar ambos cambios (producto y log)
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return CreatedAtAction(nameof(GetMovimientos), new { id = movimiento.Id }, new { 
                    message = "Movimiento registrado y stock actualizado con éxito.",
                    movimiento = movimiento 
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                // Registrar el error para auditoría interna
                Console.WriteLine($"Error al registrar movimiento: {ex.Message}");
                return StatusCode(500, new { message = "Ocurrió un error en el servidor al procesar la transacción." });
            }
        }

        // GET: api/movimientos
        /// <summary>
        /// Obtiene todos los movimientos de inventario para auditoría.
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Dueño,encargado")] // Nivel de auditoría alto
        public async Task<ActionResult<IEnumerable<MovimientoInventario>>> GetMovimientos()
        {
            return await _context.MovimientosInventario
                .Include(m => m.Producto) // Incluir información del producto
                .Include(m => m.Usuario)  // Incluir información del usuario
                .OrderByDescending(m => m.Fecha) // Más reciente primero
                .Take(500) // Limitar la cantidad de registros devueltos para evitar sobrecarga
                .ToListAsync();
        }

        // GET: api/movimientos/producto/5
        /// <summary>
        /// Obtiene el historial de movimientos de un producto específico.
        /// </summary>
        [HttpGet("producto/{productoId}")]
        public async Task<ActionResult<IEnumerable<MovimientoInventario>>> GetMovimientosByProducto(int productoId)
        {
            var movimientos = await _context.MovimientosInventario
                .Where(m => m.Producto_Id == productoId)
                .Include(m => m.Usuario)
                .OrderByDescending(m => m.Fecha)
                .ToListAsync();

            if (!movimientos.Any())
            {
                return NotFound(new { message = $"No se encontraron movimientos para el Producto ID {productoId}." });
            }

            return movimientos;
        }
    }
}
