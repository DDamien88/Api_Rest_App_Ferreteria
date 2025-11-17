using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace FerreteriaAPI.Models
{
   [Keyless]
    public class ReporteVentas
    {
        public string? Dia { get; set; }
        public double? TotalVentas { get; set; }

        public string? Producto { get; set; }
        public int? CantidadVendida { get; set; }
    }
}