using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FerreteriaAPI.Models
{

    [Table("reportes_ventas")] 
    public class ReporteVentas
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("fecha")]
        public DateTime Fecha { get; set; }

        [Required]
        [Column("total_ventas", TypeName = "decimal(12, 2)")]
        public decimal TotalVentas { get; set; }

        [Required]
        [Column("cantidad_productos")]
        public int CantidadProductos { get; set; }

        [Column("producto_mas_vendido")]
        [StringLength(150)]
        public string? ProductoMasVendido { get; set; } 
    }
}
