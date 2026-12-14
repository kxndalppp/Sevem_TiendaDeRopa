using Abstracciones;
using Microsoft.AspNetCore.Identity;

namespace LogicaDeNegocio;

public sealed class CuentaClienteBL(
    ICuentaClienteDA datos,
    IPasswordHasher<CuentaCliente> passwordHasher) : ICuentaClienteBL
{
    public async Task<ResultadoRegistroCliente> RegistrarAsync(string nombre, string correo, string telefono, string password)
    {
        var cuenta = new CuentaCliente
        {
            Nombre = nombre.Trim(),
            Correo = NormalizarCorreo(correo),
            Telefono = telefono.Trim()
        };
        var passwordHash = passwordHasher.HashPassword(cuenta, password);
        return await datos.RegistrarAsync(cuenta.Nombre, cuenta.Correo, cuenta.Telefono, passwordHash);
    }

    public async Task<CuentaCliente?> ValidarCredencialesAsync(string correo, string password)
    {
        var cuenta = await datos.BuscarPorCorreoAsync(NormalizarCorreo(correo));
        if (cuenta is null)
            return null;

        var resultado = passwordHasher.VerifyHashedPassword(cuenta, cuenta.PasswordHash, password);
        return resultado == PasswordVerificationResult.Failed ? null : cuenta;
    }

    public Task<CuentaCliente?> ObtenerAsync(int usuarioId) => datos.ObtenerAsync(usuarioId);

    public Task<ResultadoActualizarCuentaCliente> ActualizarDatosAsync(
        int usuarioId, string nombre, string correo, string telefono) =>
        datos.ActualizarDatosAsync(usuarioId, nombre.Trim(), NormalizarCorreo(correo), telefono.Trim());

    public Task<IReadOnlyList<DireccionCliente>> ListarDireccionesAsync(int usuarioId) => datos.ListarDireccionesAsync(usuarioId);

    public Task<DireccionCliente?> ObtenerDireccionAsync(int usuarioId, int direccionId) => datos.ObtenerDireccionAsync(usuarioId, direccionId);

    public Task<ResultadoGuardarDireccion> GuardarDireccionAsync(DireccionCliente direccion, bool establecerComoPredeterminada)
    {
        direccion.Etiqueta = direccion.Etiqueta.Trim();
        direccion.Provincia = direccion.Provincia.Trim();
        direccion.Canton = direccion.Canton.Trim();
        direccion.Distrito = direccion.Distrito.Trim();
        direccion.OtrasSenas = direccion.OtrasSenas.Trim();
        return datos.GuardarDireccionAsync(direccion, establecerComoPredeterminada);
    }

    public Task<bool> EstablecerDireccionPredeterminadaAsync(int usuarioId, int direccionId) =>
        datos.EstablecerDireccionPredeterminadaAsync(usuarioId, direccionId);

    public Task<ResultadoEliminarDireccion> EliminarDireccionAsync(int usuarioId, int direccionId) =>
        datos.EliminarDireccionAsync(usuarioId, direccionId);

    public Task<IReadOnlyDictionary<int, int>> ObtenerCarritoPersistenteAsync(int usuarioId) =>
        datos.ObtenerCarritoPersistenteAsync(usuarioId);

    public Task GuardarCarritoPersistenteAsync(int usuarioId, IReadOnlyDictionary<int, int> carrito) =>
        datos.GuardarCarritoPersistenteAsync(usuarioId, carrito);

    public Task<IReadOnlyList<int>> ListarIdsFavoritosAsync(int usuarioId) => datos.ListarIdsFavoritosAsync(usuarioId);

    public Task<IReadOnlyList<ProductoCatalogo>> ListarFavoritosAsync(int usuarioId) => datos.ListarFavoritosAsync(usuarioId);

    public Task<bool?> CambiarFavoritoAsync(int usuarioId, int productoId) => datos.CambiarFavoritoAsync(usuarioId, productoId);

    public Task<bool> CrearTokenRestablecimientoAsync(string correo, string tokenHash, DateTime venceEnUtc) =>
        datos.CrearTokenRestablecimientoAsync(NormalizarCorreo(correo), tokenHash, venceEnUtc);

    public async Task<bool> RestablecerPasswordAsync(string tokenHash, string password)
    {
        var cuentaTemporal = new CuentaCliente();
        var passwordHash = passwordHasher.HashPassword(cuentaTemporal, password);
        return await datos.RestablecerPasswordAsync(tokenHash, passwordHash);
    }

    public async Task<CalificacionProducto> ObtenerCalificacionProductoAsync(int productoId, int? usuarioId)
    {
        var calificacion = await datos.ObtenerCalificacionProductoAsync(productoId, usuarioId);
        calificacion.Resenas = await datos.ListarResenasProductoAsync(productoId);
        return calificacion;
    }

    public Task<IReadOnlyList<ResenaAdministrativa>> ListarResenasAdministrativasAsync() => datos.ListarResenasAdministrativasAsync();
    public Task<bool> CambiarModeracionResenaAsync(int usuarioId, int productoId, string estado) => datos.CambiarModeracionResenaAsync(usuarioId, productoId, estado);
    public Task<(bool Eliminada, string? ImagenBlobName)> EliminarResenaAdministrativaAsync(int usuarioId, int productoId) => datos.EliminarResenaAdministrativaAsync(usuarioId, productoId);

    public Task<GuardarCalificacionResultado> GuardarCalificacionAsync(
        int usuarioId, int productoId, int calificacion, string? resena, string? imagenBlobName, bool quitarImagen) =>
        datos.GuardarCalificacionAsync(usuarioId, productoId, calificacion, resena, imagenBlobName, quitarImagen);

    public Task<ResultadoCancelarPedidoCliente> CancelarPedidoClienteAsync(int usuarioId, int pedidoId) =>
        datos.CancelarPedidoClienteAsync(usuarioId, pedidoId);

    public Task<IReadOnlyList<ItemCarritoCliente>> ListarItemsPedidoAsync(int usuarioId, int pedidoId) =>
        datos.ListarItemsPedidoAsync(usuarioId, pedidoId);

    public Task<IEnumerable<PedidoCuentaCliente>> ListarPedidosAsync(int usuarioId) => datos.ListarPedidosAsync(usuarioId);
    public Task<IReadOnlyList<NotificacionCliente>> ListarNotificacionesAsync(int usuarioId) => datos.ListarNotificacionesAsync(usuarioId);
    public Task<int> ContarNotificacionesNoLeidasAsync(int usuarioId) => datos.ContarNotificacionesNoLeidasAsync(usuarioId);
    public Task MarcarNotificacionesLeidasAsync(int usuarioId) => datos.MarcarNotificacionesLeidasAsync(usuarioId);
    public Task<ResultadoEliminarCuenta> EliminarCuentaAsync(int usuarioId) => datos.EliminarCuentaAsync(usuarioId);
    public Task<bool> CancelarAvisoReposicionAsync(int usuarioId, int varianteId) =>
        datos.CancelarAvisoReposicionAsync(usuarioId, varianteId);

    public Task<bool> SolicitarAvisoReposicionAsync(int usuarioId, int varianteId) => datos.SolicitarAvisoReposicionAsync(usuarioId, varianteId);
    public Task<bool> ConfigurarRecordatorioAsync(int usuarioId, bool habilitar) => datos.ConfigurarRecordatorioAsync(usuarioId, habilitar);
    public Task<PaginaClientes> ListarClientesAdministrativosAsync(string? busqueda, int pagina, int cantidadPorPagina, string? segmento) => datos.ListarClientesAdministrativosAsync(busqueda, pagina, cantidadPorPagina, segmento);
    public Task<bool> CambiarSuspensionClienteAsync(int usuarioId, bool suspendida) => datos.CambiarSuspensionClienteAsync(usuarioId, suspendida);
    public Task<CuentaCliente?> ObtenerClienteAdministrativoAsync(int usuarioId) => datos.ObtenerClienteAdministrativoAsync(usuarioId);
    public Task<IEnumerable<PedidoClienteAdministrativo>> ListarPedidosClienteAdministrativoAsync(int usuarioId) => datos.ListarPedidosClienteAdministrativoAsync(usuarioId);
    public Task<int> ContarClientesAsync() => datos.ContarClientesAsync();

    private static string NormalizarCorreo(string correo) => correo.Trim().ToUpperInvariant();
}
