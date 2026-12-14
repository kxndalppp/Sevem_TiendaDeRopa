namespace Abstracciones;

public sealed record EventoAdmin(long EventoId, DateTime FechaUtc, int AdministradorId,
    string Controlador, string Accion, int EstadoHttp, string Solicitud);

public interface IAuditoriaDA
{
    Task RegistrarAsync(int administradorId, string controlador, string accion, int estadoHttp, string solicitud);
    Task<IEnumerable<EventoAdmin>> ConsultarAsync(int? administradorId, long? antesDe);
}
