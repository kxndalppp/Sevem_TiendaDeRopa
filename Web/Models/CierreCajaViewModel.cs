using System.ComponentModel.DataAnnotations;
using Abstracciones;

namespace Web.Models;

public sealed class CierreCajaViewModel
{
    [DataType(DataType.Date)]
    public DateTime FechaCaja { get; set; }

    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "Ingresá un monto válido.")]
    public decimal FondoInicial { get; set; }

    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "Ingresá un monto válido.")]
    public decimal EfectivoContado { get; set;}

    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "Ingresá un monto válido.")]
    public decimal SinpeContado { get; set; }

    public decimal EfectivoEsperado { get; set; }
    public decimal SinpeEsperado { get; set; }
    public decimal IngresosExtra { get; set; }
    public decimal Egresos { get; set; }
    public List<MovimientoCaja> Movimientos { get; set; } = [];
    public int VentasEfectivo { get; set;}
    public int VentasSinpe { get; set; }
    public DateTime? CerradoEnUtc { get; set; }
    public bool Cerrada => CerradoEnUtc.HasValue;
    public decimal DiferenciaEfectivo => EfectivoContado - EfectivoEsperado;
    public decimal DiferenciaSinpe => SinpeContado - SinpeEsperado;
}

public sealed class MovimientoCajaViewModel
{
    [DataType(DataType.Date)]
    public DateTime FechaCaja { get; set; }

    [Required]
    [RegularExpression("Ingreso|Egreso", ErrorMessage = "Seleccioná ingreso o egreso.")]
    public string Tipo { get; set; } = "Ingreso";

    [Required]
    [StringLength(200)]
    public string Descripcion { get; set; } = "";

    [Range(typeof(decimal), "0.01", "100000000", ErrorMessage = "El monto debe ser mayor que cero.")]
    public decimal Monto { get; set; }
}

public sealed class CuponNuevoViewModel
{
    public DateOnly? ValidoHasta { get; set; }
    [Range(1,int.MaxValue)]
    public int? LimiteUsos { get; set; }
    [Range(1,int.MaxValue)]
    public int? LimitePorCliente { get; set; }
    public bool PrimeraCompra { get; set; }
    [Range(1,int.MaxValue)]
    public int? DestinatarioId { get; set; }

    [Required(ErrorMessage = "Ingresá el código del cupón.")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "El código debe tener entre 3 y 30 caracteres.")]
    [RegularExpression("^[A-Za-z0-9-]+$", ErrorMessage = "Usá solo letras, números y guiones.")]
    public string Codigo { get; set; } = "";

    [Required]
    [RegularExpression("^(Porcentaje|MontoFijo)$", ErrorMessage = "Seleccioná un tipo de descuento válido.")]
    public string Tipo { get; set; } = "Porcentaje";

    [Range(typeof(decimal), "0.01", "10000000", ParseLimitsInInvariantCulture = true, ErrorMessage = "El descuento debe ser mayor que cero.")]
    public decimal Valor { get; set; }
}

public sealed class CuponActualizarViewModel
{
    [Range(1, int.MaxValue)]
    public int CuponId { get; set; }

    [Required(ErrorMessage = "Ingresá el código del cupón.")]
    [StringLength(30, MinimumLength = 3)]
    [RegularExpression("^[A-Za-z0-9-]+$", ErrorMessage = "Usá solo letras, números y guiones.")]
    public string Codigo { get; set; } = "";

    [Required]
    [RegularExpression("^(Porcentaje|MontoFijo)$")]
    public string Tipo { get; set; } = "Porcentaje";

    [Range(typeof(decimal), "0.01", "10000000", ParseLimitsInInvariantCulture = true)]
    public decimal Valor { get; set; }
}

public sealed class PromocionesViewModel
{
    public CuponNuevoViewModel Nuevo { get; set; } = new();
    public IReadOnlyList<CuponDescuento> Cupones { get; set; } = [];
}
