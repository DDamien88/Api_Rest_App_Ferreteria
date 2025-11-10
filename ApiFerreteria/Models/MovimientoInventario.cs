using FerreteriaAPI.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FerreteriaAPI.Models
{
    [Table("movimientos_stock")]
    public class MovimientoInventario
    {
        public int Id { get; set; }

        [Required]
        public int Producto_Id { get; set; }

        [Required]
        public int Usuario_Id { get; set; } // El usuario que realizó la acción

        [Required]
        [StringLength(100)]
        // Ej: "Entrada por compra", "Salida por venta", "Ajuste de inventario"
        public string Tipo { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser positiva")]
        public int Cantidad { get; set; }

        [StringLength(255)]
        public string? Observacion { get; set; } // Puede ser nulo

        // Corresponde a 'fecha' en tu tabla, con valor por defecto
        public DateTime Fecha { get; set; } = DateTime.Now;

        // Propiedades de navegación (Opcional, pero recomendado para EF Core)
        [ForeignKey("Producto_Id")]
        public Producto? Producto { get; set; }

        [ForeignKey("Usuario_Id")]
        public Usuario? Usuario { get; set; }
    }
}
