using FerreteriaAPI.Data;
using FerreteriaAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ReporteVentasController : ControllerBase
{
    private readonly FerreteriaContext _context;

    public ReporteVentasController(FerreteriaContext context)
    {
        _context = context;
    }

    // GET api/reporteVentas
    [HttpGet]
    public ActionResult<IEnumerable<ReporteVentas>> ObtenerTodo()
    {
        var ventasPorDia = _context.Ventas
            .GroupBy(v => v.fecha_venta.Date)
            .Select(g => new ReporteVentas
            {
                Dia = g.Key.ToString("yyyy-MM-dd"),
                TotalVentas = (double?)g.Sum(x => x.total)
            })
            .ToList();

        var productosMasVendidos = _context.DetallesVenta
            .Include(d => d.Producto)
            .GroupBy(d => d.Producto.Nombre)
            .Select(g => new ReporteVentas
            {
                Producto = g.Key,
                CantidadVendida = g.Sum(x => x.cantidad)
            })
            .ToList();

        // Unimos todo en una sola lista
        var result = new List<ReporteVentas>();
        result.AddRange(ventasPorDia);
        result.AddRange(productosMasVendidos);

        return Ok(result);
    }

        [HttpGet("rango")]
    public ActionResult<IEnumerable<ReporteVentas>> ObtenerPorRango(
        [FromQuery] DateTime fechaInicio,
        [FromQuery] DateTime fechaFin)
    {
        // Normalizar fechas
        fechaInicio = fechaInicio.Date;
        fechaFin = fechaFin.Date.AddDays(1).AddSeconds(-1);

        var ventasPorDia = _context.Ventas
            .Where(v => v.fecha_venta >= fechaInicio && v.fecha_venta <= fechaFin)
            .GroupBy(v => v.fecha_venta.Date)
            .Select(g => new ReporteVentas
            {
                Dia = g.Key.ToString("yyyy-MM-dd"),
                TotalVentas = (double?)g.Sum(x => x.total)
            })
            .ToList();

        var productosMasVendidos = _context.DetallesVenta
            .Include(d => d.Producto)
            .Where(d => d.Venta.fecha_venta >= fechaInicio && d.Venta.fecha_venta <= fechaFin)
            .GroupBy(d => d.Producto.Nombre)
            .Select(g => new ReporteVentas
            {
                Producto = g.Key,
                CantidadVendida = g.Sum(x => x.cantidad)
            })
            .ToList();

        var result = new List<ReporteVentas>();
        result.AddRange(ventasPorDia);
        result.AddRange(productosMasVendidos);

        return Ok(result);
    }
}

