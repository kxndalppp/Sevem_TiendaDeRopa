namespace Abstracciones;

public sealed record SaldoCliente(long Ganados, long Canjeados, long Disponibles)
{
    public string Nivel => Ganados >= 250 ? "Oro" : Ganados >= 100 ? "Plata" : "Inicial";
    public long? Siguiente => Ganados >= 250 ? null : Ganados >= 100 ? 250 : 100;
}

public sealed record PremioCliente(string Codigo, decimal Valor, bool Disponible);
public sealed record EsperaCliente(int VarianteId, string Producto, string Talla, string Color);
public sealed record BeneficiosCliente(SaldoCliente Saldo, bool Recordatorio,
    IReadOnlyList<PremioCliente> Premios, IReadOnlyList<EsperaCliente> Esperas);

public interface IFidelidadDA
{
    Task<BeneficiosCliente?> ConsultarAsync(int usuarioId);
    Task<string> CanjearAsync(int usuarioId, Guid intentoId, int premio);
}
