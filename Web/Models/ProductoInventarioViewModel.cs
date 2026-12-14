using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Web.Models;

public sealed class ProductoInventarioViewModel
{
    [BindNever]
    public IEnumerable<SelectListItem> Marcas { get; set; } = [];
    [BindNever]
    public IEnumerable<SelectListItem> Categorias { get; set; } = [];

    [Range(0, int.MaxValue)]
    public int ProductoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccioná una marca.")]
    public int MarcaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccioná una categoría.")]
    public int CategoriaId { get; set; }

    [Required(ErrorMessage = "Escribí el nombre del producto.")]
    [StringLength(120)]
    public string Nombre { get; set; } = "";

    [StringLength(1000)]
    public string? Descripcion { get; set; }

    [Range(typeof(decimal), "0.01", "99999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "El precio debe ser mayor que cero.")]
    public decimal Precio { get; set; }

    [Range(typeof(decimal), "0", "99999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "El precio anterior no puede ser negativo.")]
    public decimal? PrecioAnterior { get; set; }

    public bool Exclusivo { get; set; }

    [Required]
    public string TipoProducto { get; set; } = "MarcaPropia";

    [Required, StringLength(30)]
    public string EstadoPrenda { get; set; } = "Sin especificar";

    [StringLength(80)]
    public string? MarcaOriginal { get; set; }

    [StringLength(60)]
    public string? EpocaEstilo { get; set; }

    [StringLength(1200)]
    public string? MedidasReales { get; set; }

    [StringLength(1000)]
    public string? DetallesEstado { get; set; }

    [StringLength(300)]
    public string? ReferenciaCalce { get; set; }

    public bool EsPiezaUnica { get; set; }

    public bool Publicado { get; set; } = true;
    public bool Destacado { get; set; }

    [StringLength(4050)]
    public string? Imagenes { get; set; }
}

public sealed class VarianteInventarioViewModel
{
    [Range(1, int.MaxValue)]
    public int ProductoId { get; set; }

    [Required(ErrorMessage = "Escribí una talla.")]
    [StringLength(10)]
    public string Talla { get; set; } = "";

    [Required(ErrorMessage = "Escribí un color.")]
    [StringLength(30)]
    public string Color { get; set; } = "";

    [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo.")]
    public int Stock { get; set; }
}

public sealed class AjustarStockViewModel
{
    [Range(1, int.MaxValue)]
    public int ProductoId { get; set; }

    [Range(1, int.MaxValue)]
    public int VarianteId { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo.")]
    public int Stock { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "El mínimo no puede ser negativo.")]
    public int StockMinimo { get; set; }
}
