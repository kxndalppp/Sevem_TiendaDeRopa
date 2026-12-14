using Abstracciones;

namespace LogicaDeNegocio;

public sealed class ContenidoTiendaBL(IContenidoTiendaDA datos, CacheNavegacion cache) : IContenidoTiendaBL
{
    public Task<IReadOnlyList<BannerInicio>> ListarBannersAsync(bool soloActivos) => datos.ListarBannersAsync(soloActivos);
    public Task<bool> GuardarBannerAsync(BannerInicio banner) => datos.GuardarBannerAsync(banner);
    public Task<bool> CambiarEstadoBannerAsync(int bannerId, bool activo) => datos.CambiarEstadoBannerAsync(bannerId, activo);
    public Task<IReadOnlyList<ColeccionTienda>> ListarColeccionesAsync(bool soloActivas) => datos.ListarColeccionesAsync(soloActivas);
    public Task<bool> GuardarColeccionAsync(ColeccionTienda coleccion, IReadOnlyList<int> productosIds) => datos.GuardarColeccionAsync(coleccion, productosIds);
    public Task<IReadOnlyList<SeleccionInicio>> ListarSeleccionesInicioAsync() => datos.ListarSeleccionesInicioAsync();
    public Task<bool> GuardarSeleccionesInicioAsync(IReadOnlyList<SeleccionInicio> selecciones) => datos.GuardarSeleccionesInicioAsync(selecciones);
    public Task<IEnumerable<OpcionInventario>> ListarMarcasAsync() => cache.MarcasAsync(datos.ListarMarcasAsync);
    public Task<bool> GuardarMarcaAsync(int marcaId, string nombre) => datos.GuardarMarcaAsync(marcaId, nombre.Trim());
    public Task<ContenidoMarca?> ObtenerContenidoMarcaAsync(int marcaId) => datos.ObtenerContenidoMarcaAsync(marcaId);
    public Task<bool> GuardarContenidoMarcaAsync(ContenidoMarca marca) => datos.GuardarContenidoMarcaAsync(marca);
    public Task<IReadOnlyList<PreguntaFrecuente>> ListarPreguntasFrecuentesAsync(bool soloActivas) => datos.ListarPreguntasFrecuentesAsync(soloActivas);
    public Task<bool> GuardarPreguntaFrecuenteAsync(PreguntaFrecuente pregunta) => datos.GuardarPreguntaFrecuenteAsync(pregunta);
    public Task<bool> CambiarEstadoPreguntaFrecuenteAsync(int preguntaId, bool activa) => datos.CambiarEstadoPreguntaFrecuenteAsync(preguntaId, activa);
    public Task<bool> EliminarPreguntaFrecuenteAsync(int preguntaId) => datos.EliminarPreguntaFrecuenteAsync(preguntaId);
    public Task<IReadOnlyList<PaginaInformativa>> ListarPaginasInformativasAsync() => datos.ListarPaginasInformativasAsync();
    public Task<PaginaInformativa?> ObtenerPaginaInformativaAsync(string clave, bool soloActiva) => datos.ObtenerPaginaInformativaAsync(clave, soloActiva);
    public Task<bool> GuardarPaginaInformativaAsync(PaginaInformativa pagina) => datos.GuardarPaginaInformativaAsync(pagina);
    public Task<bool> GuardarSuscripcionLanzamientoAsync(int coleccionId, string correo) => datos.GuardarSuscripcionLanzamientoAsync(coleccionId, correo.Trim().ToLowerInvariant());
    public Task<IReadOnlyList<string>> ListarSuscripcionesPendientesAsync(int coleccionId) => datos.ListarSuscripcionesPendientesAsync(coleccionId);
    public Task<bool> MarcarAvisoLanzamientoEnviadoAsync(int coleccionId, string correo) => datos.MarcarAvisoLanzamientoEnviadoAsync(coleccionId, correo.Trim().ToLowerInvariant());
    public Task<bool> MarcarLanzamientoNotificadoAsync(int coleccionId) => datos.MarcarLanzamientoNotificadoAsync(coleccionId);
}
