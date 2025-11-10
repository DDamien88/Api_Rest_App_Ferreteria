using FerreteriaAPI.Data;
using FerreteriaAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FerreteriaAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ReporteVentasController : ControllerBase
    {
        private readonly FerreteriaContext _context;

        public ReporteVentasController(FerreteriaContext context)
        {
            _context = context;
        }

        // GET: api/reporteVentas
        /// <summary>
        /// Obtiene todas las estadísticas diarias guardadas, ordenadas por fecha.
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Dueño, Encargado")]
        public async Task<ActionResult<IEnumerable<ReporteVentas>>> GetEstadisticas()
        {
            return await _context.ReporteVentas
                .OrderByDescending(e => e.Fecha)
                .ToListAsync();
        }

        // GET: api/reporteVentas/rango?fechaInicio=...&fechaFin=...
        /// <summary>
        /// Obtiene estadísticas en un rango de fechas.
        /// </summary>
        [HttpGet("rango")]
        [Authorize(Roles = "Dueño, Encargado")]
        public async Task<ActionResult<IEnumerable<ReporteVentas>>> GetEstadisticasPorRango(
            [FromQuery] DateTime fechaInicio,
            [FromQuery] DateTime fechaFin)
        {
            // Normalizar fechas para incluir todo el día de inicio y fin
            var inicio = fechaInicio.Date;
            var fin = fechaFin.Date.AddDays(1).AddSeconds(-1); // Fin del día

            if (inicio > fin)
            {
                return BadRequest("La fecha de inicio no puede ser posterior a la fecha de fin.");
            }

            return await _context.ReporteVentas
                .Where(e => e.Fecha >= inicio && e.Fecha <= fin)
                .OrderBy(e => e.Fecha)
                .ToListAsync();
        }


        // POST: api/estadisticas/generar
        /// <summary>
        /// Genera y guarda la estadística diaria para una fecha específica (o la fecha actual si no se provee).
        /// REQUIERE ROL 'Dueño'
        /// </summary>
        [HttpPost("generar")]
        [Authorize(Roles = "Dueño,encargado")]
        public async Task<IActionResult> GenerarEstadisticaDiaria([FromQuery] DateTime? fecha = null)
        {
            // La fecha de cálculo se normaliza al inicio del día.
            var fechaCalculo = (fecha ?? DateTime.Today).Date;

            // 1. Verificar si ya existe un registro para esta fecha
            if (await _context.ReporteVentas.AnyAsync(e => e.Fecha.Date == fechaCalculo))
            {
                return Conflict($"La estadística para la fecha {fechaCalculo:yyyy-MM-dd} ya ha sido generada.");
            }

            // -------------------------------------------------------------------------------------------------
            // !!! Lógica de Cálculo (SIMULADA) !!!
            // En un caso real, aquí deberías consultar tus tablas de Venta y DetalleVenta.
            // -------------------------------------------------------------------------------------------------

            // 2. Generar la estadística diaria
            var estadistica = new ReporteVentas
            {
                Fecha = fechaCalculo,
                TotalVentas = 0.00m,
                CantidadProductos = 0,
                ProductoMasVendido = null
            };


            // SIMULACIÓN: Asumimos que hoy se vendieron 10 productos en total, por un valor de 500.00
            // y que el Producto 3 (Martillo) fue el más vendido.
            /*var estadistica = new ReporteVentas
            {
                Fecha = fechaCalculo,
                TotalVentas = 500.00m, 
                CantidadProductos = 10,
                ProductoMasVendido = "Martillo Demoledor (Simulado ID 3)"
            };*/

            // SIMULACIÓN DE CÁLCULO REAL (Si tuvieras la tabla de Ventas):

            var ventasDelDia = await _context.ReporteVentas
                .Where(v => v.Fecha.Date == fechaCalculo)
                .ToListAsync();

            if (!ventasDelDia.Any())
            {
                return NotFound($"No se encontraron ventas para la fecha {fechaCalculo:yyyy-MM-dd}.");
            }

            try
            {
                _context.ReporteVentas.Add(estadistica);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetEstadisticas), new { id = estadistica.Id }, estadistica);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al guardar la estadística.", error = ex.Message });
            }
        }
    }
}
