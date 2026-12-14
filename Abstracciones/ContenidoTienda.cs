namespace Abstracciones;

public sealed class BannerInicio
{
    public int BannerId { get; set; }
    public string Titulo { get; set; } = "";
    public string? Enlace { get; set; }
    public string ImagenBlobName { get; set; } = "";
    public int Orden { get; set; }
    public bool Activo { get; set; }
}

public sealed class ColeccionTienda
{
    public int ColeccionId { get; set; }
    public string Nombre { get; set; } = "";
    public string? Descripcion { get; set; }
    public string? ImagenBlobName { get; set; }
    public bool Activa { get; set; }
    public bool Destacada { get; set; }
    public int Orden { get; set; }
    public string ProductosIds { get; set; } = "";
    public bool EsLanzamiento { get; set; }
    public DateTime? LanzamientoEnUtc { get; set; }
    public DateTime? AvisosEnviadosEnUtc { get; set; }
    public int SuscriptoresPendientes { get; set; }
}

public sealed class ContenidoMarca
{
    public int MarcaId { get; set; }
    public string? Eslogan { get; set; }
    public string? Historia { get; set; }
    public string? ImagenPortadaUrl { get; set; }
}

public sealed class SeleccionInicio
{
    public string Tipo { get; set; } = "Producto";
    public int ReferenciaId { get; set; }
    public string Nombre { get; set; } = "";
    public int Orden { get; set; }
}

public sealed class PreguntaFrecuente
{
    public int PreguntaId { get; set; }
    public string Pregunta { get; set; } = "";
    public string Respuesta { get; set; } = "";
    public int Orden { get; set; }
    public bool Activa { get; set; }
}

public sealed class PaginaInformativa
{
    public string Clave { get; set; } = "";
    public string Titulo { get; set; } = "";
    public string Contenido { get; set; } = "";
    public bool Activa { get; set; }
    public DateTime ActualizadaEnUtc { get; set; }
}

public interface IContenidoTiendaDA
{
    Task<IReadOnlyList<BannerInicio>> ListarBannersAsync(bool soloActivos);
    Task<bool> GuardarBannerAsync(BannerInicio banner);
    Task<bool> CambiarEstadoBannerAsync(int bannerId, bool activo);
    Task<IReadOnlyList<ColeccionTienda>> ListarColeccionesAsync(bool soloActivas);
    Task<bool> GuardarColeccionAsync(ColeccionTienda coleccion, IReadOnlyList<int> productosIds);
    Task<IReadOnlyList<SeleccionInicio>> ListarSeleccionesInicioAsync();
    Task<bool> GuardarSeleccionesInicioAsync(IReadOnlyList<SeleccionInicio> selecciones);
    Task<IEnumerable<OpcionInventario>> ListarMarcasAsync();
    Task<bool> GuardarMarcaAsync(int marcaId, string nombre);
    Task<ContenidoMarca?> ObtenerContenidoMarcaAsync(int marcaId);
    Task<bool> GuardarContenidoMarcaAsync(ContenidoMarca marca);
    Task<IReadOnlyList<PreguntaFrecuente>> ListarPreguntasFrecuentesAsync(bool soloActivas);
    Task<bool> GuardarPreguntaFrecuenteAsync(PreguntaFrecuente pregunta);
    Task<bool> CambiarEstadoPreguntaFrecuenteAsync(int preguntaId, bool activa);
    Task<bool> EliminarPreguntaFrecuenteAsync(int preguntaId);
    Task<IReadOnlyList<PaginaInformativa>> ListarPaginasInformativasAsync();
    Task<PaginaInformativa?> ObtenerPaginaInformativaAsync(string clave, bool soloActiva);
    Task<bool> GuardarPaginaInformativaAsync(PaginaInformativa pagina);
    Task<bool> GuardarSuscripcionLanzamientoAsync(int coleccionId, string correo);
    Task<IReadOnlyList<string>> ListarSuscripcionesPendientesAsync(int coleccionId);
    Task<bool> MarcarAvisoLanzamientoEnviadoAsync(int coleccionId, string correo);
    Task<bool> MarcarLanzamientoNotificadoAsync(int coleccionId);
}

public interface IContenidoTiendaBL
{
    Task<IReadOnlyList<BannerInicio>> ListarBannersAsync(bool soloActivos);
    Task<bool> GuardarBannerAsync(BannerInicio banner);
    Task<bool> CambiarEstadoBannerAsync(int bannerId, bool activo);
    Task<IReadOnlyList<ColeccionTienda>> ListarColeccionesAsync(bool soloActivas);
    Task<bool> GuardarColeccionAsync(ColeccionTienda coleccion, IReadOnlyList<int> productosIds);
    Task<IReadOnlyList<SeleccionInicio>> ListarSeleccionesInicioAsync();
    Task<bool> GuardarSeleccionesInicioAsync(IReadOnlyList<SeleccionInicio> selecciones);
    Task<IEnumerable<OpcionInventario>> ListarMarcasAsync();
    Task<bool> GuardarMarcaAsync(int marcaId, string nombre);
    Task<ContenidoMarca?> ObtenerContenidoMarcaAsync(int marcaId);
    Task<bool> GuardarContenidoMarcaAsync(ContenidoMarca marca);
    Task<IReadOnlyList<PreguntaFrecuente>> ListarPreguntasFrecuentesAsync(bool soloActivas);
    Task<bool> GuardarPreguntaFrecuenteAsync(PreguntaFrecuente pregunta);
    Task<bool> CambiarEstadoPreguntaFrecuenteAsync(int preguntaId, bool activa);
    Task<bool> EliminarPreguntaFrecuenteAsync(int preguntaId);
    Task<IReadOnlyList<PaginaInformativa>> ListarPaginasInformativasAsync();
    Task<PaginaInformativa?> ObtenerPaginaInformativaAsync(string clave, bool soloActiva);
    Task<bool> GuardarPaginaInformativaAsync(PaginaInformativa pagina);
    Task<bool> GuardarSuscripcionLanzamientoAsync(int coleccionId, string correo);
    Task<IReadOnlyList<string>> ListarSuscripcionesPendientesAsync(int coleccionId);
    Task<bool> MarcarAvisoLanzamientoEnviadoAsync(int coleccionId, string correo);
    Task<bool> MarcarLanzamientoNotificadoAsync(int coleccionId);
}
