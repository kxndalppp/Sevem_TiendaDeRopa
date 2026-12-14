namespace Abstracciones;

public sealed class CuentaCliente
{
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string? DireccionProvincia { get; set; }
    public string? DireccionCanton { get; set; }
    public string? DireccionDistrito { get; set; }
    public string? DireccionOtrasSenas { get; set; }
    public int? DireccionZonaId { get; set; }
    public bool Suspendida { get; set; }
    public DateTime CreadoEn { get; set;}
}

public sealed class DireccionCliente
{
    public int DireccionId { get; set; }
    public int UsuarioId { get; set; }
    public string Etiqueta { get; set; } = "";
    public string Provincia { get; set; } = "";
    public string Canton { get; set; } = "";
    public string Distrito { get; set; } = "";
    public string OtrasSenas { get; set; } = "";
    public int ZonaId { get; set; }
    public string Zona { get; set; } = "";
    public bool EsPredeterminada { get; set; }
}

public enum ResultadoGuardarDireccion
{
    Guardada = 0,
    LimiteAlcanzado = 1,
    NoEncontrada = 2
}

public enum ResultadoEliminarDireccion
{
    Eliminada = 0,
    NoEncontrada = 1,
    EsLaUnicaDireccion = 2
}

public sealed class ItemCarritoCliente
{
    public int VarianteId { get; set; }
    public int Cantidad { get; set; }
}

public enum ResultadoCancelarPedidoCliente
{
    Cancelado = 0,
    NoEncontrado = 1,
    NoCancelable = 2,
    ApartadoVencido = 3
}

public sealed class CalificacionProducto
{
    public decimal Promedio { get; set; }
    public int Cantidad { get; set; }
    public int? CalificacionCliente { get; set; }
    public string? ResenaCliente { get; set; }
    public string? ImagenBlobNameCliente { get; set; }
    public bool PuedeCalificar { get; set; }
    public IReadOnlyList<ResenaProducto> Resenas { get; set; } = [];
}

public class ResenaProducto
{
    public string NombreCliente { get; set; } = "";
    public int Calificacion { get; set; }
    public string? Resena { get; set; }
    public string? ImagenBlobName { get; set; }
    public DateTime ActualizadoEnUtc { get; set; }
}

public sealed class ResenaAdministrativa : ResenaProducto
{
    public int UsuarioId { get; set; }
    public int ProductoId { get; set; }
    public string Producto { get; set; } = "";
    public string EstadoModeracion { get; set; } = "Aprobada";
}

public enum ResultadoGuardarCalificacion
{
    Guardada = 0,
    CompraNoVerificada = 1
}

public sealed class GuardarCalificacionResultado
{
    public ResultadoGuardarCalificacion Resultado { get; set; }
    public string? ImagenAnterior { get; set; }
}

public sealed class PedidoCuentaCliente
{
    public int PedidoId { get; set; }
    public Guid Codigo { get; set; }
    public DateTime CreadoEn { get; set; }
    public string Estado { get; set; } = "";
    public string MetodoEntrega { get; set; } = "";
    public decimal Total { get; set; }
    public string? NumeroGuia { get; set; }
}

public sealed class NotificacionCliente
{
    public long NotificacionId { get; set; }
    public int? PedidoId { get; set; }
    public string Tipo { get; set; } = "";
    public string Titulo { get; set; } = "";
    public string Mensaje { get; set; } = "";
    public bool Leida { get; set; }
    public DateTime CreadaEnUtc { get; set; }
}

public sealed class ResultadoEliminarCuenta
{
    public bool Eliminada { get; set; }
    public IReadOnlyList<string> ImagenesResena { get; set; } = [];
}

public sealed class ClienteAdministrativo
{
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Telefono { get; set; } = "";
    public DateTime CreadoEn { get; set; }
    public int PedidosCount { get; set; }
    public int PedidosAprobados12Meses { get; set; }
    public decimal Gastado { get; set; }
    public DateTime? UltimoPedidoEn { get; set; }
    public bool Suspendida { get; set; }
}

public sealed class PedidoClienteAdministrativo
{
    public int PedidoId { get; set; }
    public Guid Codigo { get; set; }
    public DateTime CreadoEn { get; set; }
    public string Estado { get; set; } = "";
    public string MetodoEntrega { get; set; } = "";
    public decimal Total { get; set; }
    public string? NumeroGuia { get; set; }
}

public enum ResultadoRegistroCliente
{
    Creado = 0,
    CorreoEnUso = 1
}

public enum ResultadoActualizarCuentaCliente
{
    Actualizada = 0,
    CorreoEnUso = 1,
    CuentaNoEncontrada = 2
}

public interface ICuentaClienteDA
{
    Task<CuentaCliente?> BuscarPorCorreoAsync(string correo);
    Task<CuentaCliente?> ObtenerAsync(int usuarioId);
    Task<ResultadoRegistroCliente> RegistrarAsync(string nombre, string correo, string telefono, string passwordHash);
    Task<ResultadoActualizarCuentaCliente> ActualizarDatosAsync(int usuarioId, string nombre, string correo, string telefono);
    Task<IReadOnlyList<DireccionCliente>> ListarDireccionesAsync(int usuarioId);
    Task<DireccionCliente?> ObtenerDireccionAsync(int usuarioId, int direccionId);
    Task<ResultadoGuardarDireccion> GuardarDireccionAsync(DireccionCliente direccion, bool establecerComoPredeterminada);
    Task<bool> EstablecerDireccionPredeterminadaAsync(int usuarioId, int direccionId);
    Task<ResultadoEliminarDireccion> EliminarDireccionAsync(int usuarioId, int direccionId);
    Task<IReadOnlyDictionary<int, int>> ObtenerCarritoPersistenteAsync(int usuarioId);
    Task GuardarCarritoPersistenteAsync(int usuarioId, IReadOnlyDictionary<int, int> carrito);
    Task<IReadOnlyList<int>> ListarIdsFavoritosAsync(int usuarioId);
    Task<IReadOnlyList<ProductoCatalogo>> ListarFavoritosAsync(int usuarioId);
    Task<bool?> CambiarFavoritoAsync(int usuarioId, int productoId);
    Task<bool> CrearTokenRestablecimientoAsync(string correo, string tokenHash, DateTime venceEnUtc);
    Task<bool> RestablecerPasswordAsync(string tokenHash, string passwordHash);
    Task<CalificacionProducto> ObtenerCalificacionProductoAsync(int productoId, int? usuarioId);
    Task<IReadOnlyList<ResenaProducto>> ListarResenasProductoAsync(int productoId);
    Task<IReadOnlyList<ResenaAdministrativa>> ListarResenasAdministrativasAsync();
    Task<bool> CambiarModeracionResenaAsync(int usuarioId, int productoId, string estado);
    Task<(bool Eliminada, string? ImagenBlobName)> EliminarResenaAdministrativaAsync(int usuarioId, int productoId);
    Task<GuardarCalificacionResultado> GuardarCalificacionAsync(int usuarioId, int productoId, int calificacion, string? resena, string? imagenBlobName, bool quitarImagen);
    Task<ResultadoCancelarPedidoCliente> CancelarPedidoClienteAsync(int usuarioId, int pedidoId);
    Task<IReadOnlyList<ItemCarritoCliente>> ListarItemsPedidoAsync(int usuarioId, int pedidoId);
    Task<IEnumerable<PedidoCuentaCliente>> ListarPedidosAsync(int usuarioId);
    Task<IReadOnlyList<NotificacionCliente>> ListarNotificacionesAsync(int usuarioId);
    Task<int> ContarNotificacionesNoLeidasAsync(int usuarioId);
    Task MarcarNotificacionesLeidasAsync(int usuarioId);
    Task<ResultadoEliminarCuenta> EliminarCuentaAsync(int usuarioId);
    Task<bool> SolicitarAvisoReposicionAsync(int usuarioId, int varianteId);
    Task<bool> CancelarAvisoReposicionAsync(int usuarioId, int varianteId);
    Task<bool> ConfigurarRecordatorioAsync(int usuarioId, bool habilitar);
    Task<PaginaClientes> ListarClientesAdministrativosAsync(string? busqueda, int pagina, int cantidadPorPagina, string? segmento);
    Task<bool> CambiarSuspensionClienteAsync(int usuarioId, bool suspendida);
    Task<CuentaCliente?> ObtenerClienteAdministrativoAsync(int usuarioId);
    Task<IEnumerable<PedidoClienteAdministrativo>> ListarPedidosClienteAdministrativoAsync(int usuarioId);
    Task<int> ContarClientesAsync();
}

public interface ICuentaClienteBL
{
    Task<ResultadoRegistroCliente> RegistrarAsync(string nombre, string correo, string telefono, string password);
    Task<CuentaCliente?> ValidarCredencialesAsync(string correo, string password);
    Task<CuentaCliente?> ObtenerAsync(int usuarioId);
    Task<ResultadoActualizarCuentaCliente> ActualizarDatosAsync(int usuarioId, string nombre, string correo, string telefono);
    Task<IReadOnlyList<DireccionCliente>> ListarDireccionesAsync(int usuarioId);
    Task<DireccionCliente?> ObtenerDireccionAsync(int usuarioId, int direccionId);
    Task<ResultadoGuardarDireccion> GuardarDireccionAsync(DireccionCliente direccion, bool establecerComoPredeterminada);
    Task<bool> EstablecerDireccionPredeterminadaAsync(int usuarioId, int direccionId);
    Task<ResultadoEliminarDireccion> EliminarDireccionAsync(int usuarioId, int direccionId);
    Task<IReadOnlyDictionary<int, int>> ObtenerCarritoPersistenteAsync(int usuarioId);
    Task GuardarCarritoPersistenteAsync(int usuarioId, IReadOnlyDictionary<int, int> carrito);
    Task<IReadOnlyList<int>> ListarIdsFavoritosAsync(int usuarioId);
    Task<IReadOnlyList<ProductoCatalogo>> ListarFavoritosAsync(int usuarioId);
    Task<bool?> CambiarFavoritoAsync(int usuarioId, int productoId);
    Task<bool> CrearTokenRestablecimientoAsync(string correo, string tokenHash, DateTime venceEnUtc);
    Task<bool> RestablecerPasswordAsync(string tokenHash, string password);
    Task<CalificacionProducto> ObtenerCalificacionProductoAsync(int productoId, int? usuarioId);
    Task<IReadOnlyList<ResenaAdministrativa>> ListarResenasAdministrativasAsync();
    Task<bool> CambiarModeracionResenaAsync(int usuarioId, int productoId, string estado);
    Task<(bool Eliminada, string? ImagenBlobName)> EliminarResenaAdministrativaAsync(int usuarioId, int productoId);
    Task<GuardarCalificacionResultado> GuardarCalificacionAsync(int usuarioId, int productoId, int calificacion, string? resena, string? imagenBlobName, bool quitarImagen);
    Task<ResultadoCancelarPedidoCliente> CancelarPedidoClienteAsync(int usuarioId, int pedidoId);
    Task<IReadOnlyList<ItemCarritoCliente>> ListarItemsPedidoAsync(int usuarioId, int pedidoId);
    Task<IEnumerable<PedidoCuentaCliente>> ListarPedidosAsync(int usuarioId);
    Task<IReadOnlyList<NotificacionCliente>> ListarNotificacionesAsync(int usuarioId);
    Task<int> ContarNotificacionesNoLeidasAsync(int usuarioId);
    Task MarcarNotificacionesLeidasAsync(int usuarioId);
    Task<ResultadoEliminarCuenta> EliminarCuentaAsync(int usuarioId);
    Task<bool> SolicitarAvisoReposicionAsync(int usuarioId, int varianteId);
    Task<bool> CancelarAvisoReposicionAsync(int usuarioId, int varianteId);
    Task<bool> ConfigurarRecordatorioAsync(int usuarioId, bool habilitar);
    Task<PaginaClientes> ListarClientesAdministrativosAsync(string? busqueda, int pagina, int cantidadPorPagina, string? segmento);
    Task<bool> CambiarSuspensionClienteAsync(int usuarioId, bool suspendida);
    Task<CuentaCliente?> ObtenerClienteAdministrativoAsync(int usuarioId);
    Task<IEnumerable<PedidoClienteAdministrativo>> ListarPedidosClienteAdministrativoAsync(int usuarioId);
    Task<int> ContarClientesAsync();
}

public sealed record SegmentosClientes(int Nuevos, int Frecuentes, int Inactivos, int Recurrentes,
    int ConCarrito, int CarritosSinCambios24h, int TotalClientes);
public sealed record PaginaClientes(IReadOnlyList<ClienteAdministrativo> Clientes, int Total,
    SegmentosClientes Segmentos);
