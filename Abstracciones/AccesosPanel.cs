namespace Abstracciones;

public sealed record PerfilPanel(int UsuarioId, string Perfil, string Concedidos, string Denegados);

public interface IAccesosPanelDA
{
    Task<PerfilPanel?> BuscarAsync(int id);
    Task<IEnumerable<PerfilPanel>> ListarAsync();
    Task<bool> ActualizarAsync(int propietario, PerfilPanel perfil);
}
