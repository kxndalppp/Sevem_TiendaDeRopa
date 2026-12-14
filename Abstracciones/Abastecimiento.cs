namespace Abstracciones;

public sealed record Proveedor(int ProveedorId, string Nombre, string? Contacto, bool Activo);
public sealed record LineaRecepcion(int VarianteId, int Cantidad,
    [property: System.Text.Json.Serialization.JsonRequired] decimal CostoUnitario);
public sealed record Recepcion(int ProveedorId, string Referencia, List<LineaRecepcion> Lineas);
public sealed record ResultadoRecepcion(int CompraId, bool Repetida);
public sealed record CompraMercancia(int CompraId, int ProveedorId, string Proveedor, string Referencia,
    DateTime RecibidaEnUtc, int AdministradorId, int Unidades, decimal Total);

public interface IAbastecimientoDA
{
    Task<IEnumerable<Proveedor>> ProveedoresAsync();
    Task<int?> GuardarProveedorAsync(Proveedor proveedor);
    Task<ResultadoRecepcion> RecibirAsync(Recepcion compra, int administradorId);
    Task<IEnumerable<CompraMercancia>> ComprasAsync(int? proveedorId, int pagina);
    Task<IEnumerable<LineaRecepcion>> DetalleAsync(int compraId);
}

public interface IAbastecimientoBL
{
    Task<IEnumerable<Proveedor>> ProveedoresAsync();
    Task<int?> GuardarProveedorAsync(Proveedor proveedor);
    Task<ResultadoRecepcion> RecibirAsync(Recepcion compra, int administradorId);
    Task<IEnumerable<CompraMercancia>> ComprasAsync(int? proveedorId, int pagina);
    Task<IEnumerable<LineaRecepcion>> DetalleAsync(int compraId);
}
