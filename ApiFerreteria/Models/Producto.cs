using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FerreteriaAPI.Models
{
    [Table("productos")]
    // Representa un producto en el inventario.
    public class Producto
    {

        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(500)]
        public string Descripcion { get; set; } = string.Empty;

        [Range(0.01, 99999.99, ErrorMessage = "El precio debe ser positivo")]
        public decimal Precio { get; set; }

        [Range(0, 99999, ErrorMessage = "El stock debe ser un número entero no negativo")]
        public int Stock { get; set; }

        [StringLength(500)]
        public string Categoria { get; set; }

        [StringLength(500)]
        public string Proveedor { get; set; }

        public string? Imagen { get; set; }

        public string? CodigoBarras { get; set; }


        public bool Estado { get; set; } = true;
        public DateTime Fecha_Creacion { get; set; } = DateTime.Now;
    }
}
