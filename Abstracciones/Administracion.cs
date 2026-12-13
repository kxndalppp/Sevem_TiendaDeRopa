namespace Abstracciones;

public sealed class CuentaAdministrador
{
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = "";
    public string Correo { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}

public enum ResultadoConfiguracionAdmin
{
    Creado = 0,
    YaExisteAdministrador = 1,
    CorreoEnUso = 2
}

public interface IAdministracionDA
{
    Task<bool> TieneAdministradorAsync();
    Task<CuentaAdministrador?> BuscarAdministradorAsync(string correo);
    Task<ResultadoConfiguracionAdmin> CrearAdministradorAsync(string nombre, string correo, string passwordHash);
}

public interface IAutenticacionAdminBL
{
    Task<bool> TieneAdministradorAsync();
    Task<ResultadoConfiguracionAdmin> ConfigurarAdministradorAsync(string nombre, string correo, string password);
    Task<CuentaAdministrador?> ValidarCredencialesAsync(string correo, string password);
}
