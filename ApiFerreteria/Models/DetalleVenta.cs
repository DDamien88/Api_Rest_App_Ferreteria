using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FerreteriaAPI.Models
{
    [Table("detalle_ventas")]
    public class DetalleVenta
    {
        [Key]
        [Column("idDetalleVenta")]
        public int IdDetalleVenta { get; set; }

        [Column("id_venta")]
        public int id_venta { get; set; }

        [Column("id_producto")]
        public int id_producto { get; set; }

        [Column("cantidad")]
        public int cantidad { get; set; }

        [Column("precio_unitario")]
        public decimal precio_unitario { get; set; }

        [Column("subtotal")]
        public decimal subtotal { get; set; }

        // Relaciones
        [ForeignKey("id_venta")]
        public Venta Venta { get; set; }

        [ForeignKey("id_producto")]
        public Producto Producto { get; set; }
    }
}
