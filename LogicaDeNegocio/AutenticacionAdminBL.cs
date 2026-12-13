using Abstracciones;
using Microsoft.AspNetCore.Identity;

namespace LogicaDeNegocio;

public sealed class AutenticacionAdminBL(
    IAdministracionDA datos,
    IPasswordHasher<CuentaAdministrador> passwordHasher) : IAutenticacionAdminBL
{
    public Task<bool> TieneAdministradorAsync() => datos.TieneAdministradorAsync();

    public Task<ResultadoConfiguracionAdmin> ConfigurarAdministradorAsync(string nombre, string correo, string password)
    {
        var cuenta = new CuentaAdministrador { Nombre = nombre.Trim(), Correo = NormalizarCorreo(correo) };
        var passwordHash = passwordHasher.HashPassword(cuenta, password);
        return datos.CrearAdministradorAsync(cuenta.Nombre, cuenta.Correo, passwordHash);
    }

    public async Task<CuentaAdministrador?> ValidarCredencialesAsync(string correo, string password)
    {
        var cuenta = await datos.BuscarAdministradorAsync(NormalizarCorreo(correo));
        if (cuenta is null)
            return null;

        var resultado = passwordHasher.VerifyHashedPassword(cuenta, cuenta.PasswordHash, password);
        return resultado == PasswordVerificationResult.Failed ? null : cuenta;
    }

    private static string NormalizarCorreo(string correo) => correo.Trim().ToUpperInvariant();
}
