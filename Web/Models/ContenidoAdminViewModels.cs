using System.ComponentModel.DataAnnotations;
using Abstracciones;

namespace Web.Models;

public sealed class ContenidoAdminViewModel
{
    public IReadOnlyList<BannerInicio> Banners { get; set; } = [];
    public IReadOnlyList<ColeccionTienda> Colecciones { get; set; } = [];
    public IReadOnlyList<OpcionInventario> Marcas { get; set; } = [];
    public IReadOnlyList<ContenidoMarca> ContenidosMarcas { get; set; } = [];
    public IReadOnlyList<OpcionInventario> Categorias { get; set; } = [];
    public IReadOnlyList<ProductoInventario> Productos { get; set; } = [];
    public IReadOnlyList<SeleccionInicio> Selecciones { get; set; } = [];
    public IReadOnlyList<PreguntaFrecuente> PreguntasFrecuentes { get; set; } = [];
    public IReadOnlyList<PaginaInformativa> PaginasInformativas { get; set; } = [];
}

public sealed class BannerInicioViewModel
{
    [Range(0, int.MaxValue)]
    public int BannerId { get; set; }

    [Required, StringLength(120)]
    public string Titulo { get; set; } = "";

    [StringLength(400)]
    public string? Enlace { get; set; }

    [Range(0, int.MaxValue)]
    public int Orden { get; set; }

    public IFormFile? Imagen { get; set; }
}

public sealed class ColeccionViewModel
{
    [Range(0, int.MaxValue)]
    public int ColeccionId { get; set; }

    [Required, StringLength(100)]
    public string Nombre { get; set; } = "";

    [StringLength(500)]
    public string? Descripcion { get; set; }

    public int[] Productos { get; set; } = [];

    public bool Activa { get; set; } = true;
    public bool Destacada { get; set; }

    [Range(0, int.MaxValue)]
    public int Orden { get; set; }

    public bool EsLanzamiento { get; set; }

    public DateTime? LanzamientoLocal { get; set; }
}

public sealed class MarcaViewModel
{
    [Range(0, int.MaxValue)]
    public int MarcaId { get; set; }

    [Required, StringLength(50)]
    public string Nombre { get; set; } = "";

    [StringLength(150)]
    public string? Eslogan { get; set; }

    [StringLength(3000)]
    public string? Historia { get; set; }

    [StringLength(400)]
    public string? ImagenPortadaUrl { get; set; }
}
