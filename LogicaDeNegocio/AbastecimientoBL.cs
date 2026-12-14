using Abstracciones;

namespace LogicaDeNegocio;

public sealed class AbastecimientoBL(IAbastecimientoDA datos) : IAbastecimientoBL
{
    public Task<IEnumerable<Proveedor>> ProveedoresAsync() => datos.ProveedoresAsync();

    public Task<int?> GuardarProveedorAsync(Proveedor proveedor)
    {
        if (proveedor.ProveedorId < 0 || string.IsNullOrWhiteSpace(proveedor.Nombre) ||
            proveedor.Nombre.Length > 120 || proveedor.Contacto?.Length > 200)
            throw new ArgumentException("Revisá el nombre y contacto del proveedor.");
        return datos.GuardarProveedorAsync(proveedor with { Nombre = proveedor.Nombre.Trim(), Contacto = proveedor.Contacto?.Trim() });
    }

    public Task<ResultadoRecepcion> RecibirAsync(Recepcion compra, int administradorId)
    {
        if (administradorId <= 0 || compra.ProveedorId <= 0 || string.IsNullOrWhiteSpace(compra.Referencia) ||
            compra.Referencia.Length > 80 || compra.Lineas is not { Count: >= 1 and <= 200 })
            throw new ArgumentException("Revisá el proveedor, referencia y detalle de la compra.");
        var ids = new HashSet<int>();
        foreach (var fila in compra.Lineas)
            if (fila is null || fila.VarianteId < 1 || !ids.Add(fila.VarianteId) ||
                fila.Cantidad is < 1 or > 100000 || fila.CostoUnitario is < 0 or > 9999999999.99m ||
                decimal.Round(fila.CostoUnitario, 2) != fila.CostoUnitario)
                throw new ArgumentException("Cada variante debe aparecer una vez, con cantidad y costo válidos.");
        return datos.RecibirAsync(compra with { Referencia = compra.Referencia.Trim() }, administradorId);
    }

    public Task<IEnumerable<CompraMercancia>> ComprasAsync(int? proveedorId, int pagina)
    {
        if (proveedorId is <= 0 || pagina is < 1 or > 1000000) throw new ArgumentException("Filtro inválido.");
        return datos.ComprasAsync(proveedorId, pagina);
    }

    public Task<IEnumerable<LineaRecepcion>> DetalleAsync(int compraId) => datos.DetalleAsync(compraId);
}
