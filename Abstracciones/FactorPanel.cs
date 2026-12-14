namespace Abstracciones;

public sealed record FactorPanel(Guid? VersionAcceso, string? SecretoProtegido, int CodigosRestantes);

public interface IFactorPanelDA
{
    Task<FactorPanel?> ObtenerAsync(int usuarioId);
    Task<bool> ActivarAsync(int usuarioId, Guid? version, string secreto, long paso, byte[][] huellas);
    Task<bool> ConsumirAsync(int usuarioId, Guid version, long? paso, byte[]? huella, bool desactivar);
}
