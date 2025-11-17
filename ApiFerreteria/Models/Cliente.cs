using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FerreteriaAPI.Models
{
    [Table("clientes")]
    public class Cliente
    {
        [Key]
        [Column("idCliente")]
        public int IdCliente { get; set; }

        [Column("nombre")]
        public string nombre { get; set; }

        [Column("apellido")]
        public string apellido { get; set; }

        [Column("dni")]
        public string dni { get; set; }

        [Column("telefono")]
        public string telefono { get; set; }

        [Column("email")]
        public string email { get; set; }

        [Column("direccion")]
        public string direccion { get; set; }

        [Column("fecha_registro")]
        public DateTime fecha_registro { get; set; }

        public ICollection<Venta> Ventas { get; set; }
    }
}
