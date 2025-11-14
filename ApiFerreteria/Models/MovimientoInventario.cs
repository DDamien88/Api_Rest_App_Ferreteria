using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FerreteriaAPI.Models
{
    [Table("movimientos_stock")]
    public class MovimientoInventario
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdStock { get; set; }

        [Required]
        public int Producto_Id { get; set; }

        [NotMapped]                            // solo para recibirlo desde la app
        public string CodigoBarras { get; set; } = string.Empty;

        [Required]
        public int Usuario_Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Tipo { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser positiva")]
        public int Cantidad { get; set; }

        [StringLength(255)]
        public string? Observacion { get; set; }

        public DateTime Fecha { get; set; } = DateTime.Now;

        [ForeignKey("Producto_Id")]
        public Producto? Producto { get; set; }

        [ForeignKey("Usuario_Id")]
        public Usuario? Usuario { get; set; }
    }
}
