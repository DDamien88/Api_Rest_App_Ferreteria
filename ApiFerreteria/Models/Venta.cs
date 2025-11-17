using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FerreteriaAPI.Models
{
    [Table("ventas")]
    public class Venta
    {
        [Key]
        [Column("idVenta")]
        public int IdVenta { get; set; }

        [Column("id_cliente")]
        public int id_cliente { get; set; }

        [Column("fecha_venta")]
        public DateTime fecha_venta { get; set; }

        [Column("total")]
        public decimal total { get; set; }

        // Relaciones
        [ForeignKey("id_cliente")]
        public Cliente Cliente { get; set; }

        public ICollection<DetalleVenta> Detalles { get; set; }
    }
}
