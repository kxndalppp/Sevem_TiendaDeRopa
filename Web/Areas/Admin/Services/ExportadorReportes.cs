using System.Data;
using Abstracciones;
using ClosedXML.Excel;
using Web.Services;

namespace Web.Areas.Admin.Services;

public sealed record ArchivoReporte(byte[] Contenido, string Tipo, string Nombre);

public sealed class ExportadorReportes(ICompraBL compra, IInventarioBL inventario, ICuentaClienteBL cuentas)
{
    public async Task<ArchivoReporte> GenerarAsync(string tipo, string formato, DateTime desdeFecha, DateTime hastaFecha, int? marcaId)
    {
        var encabezados = new List<string[]>();
        var detalle = new List<string[]>();
        var lineasPdf = new List<string>();
        ReporteVentasResultado? reporteProductos = null;
        List<ClienteAdministrativo>? clientesExport = null;
        if (tipo == "ventas")
        {
            var reporte = await compra.ObtenerReporteVentasAsync(desdeFecha, hastaFecha, marcaId);
            encabezados.Add(["Fecha", "Pedidos", "Ingresos CRC"]);
            detalle.AddRange(reporte.VentasDiarias.Select(venta => new[] { venta.Fecha.ToString("yyyy-MM-dd"), venta.Pedidos.ToString(), venta.Total.ToString("N2") }));
            lineasPdf.Add($"Periodo {desdeFecha:yyyy-MM-dd} a {hastaFecha:yyyy-MM-dd}; ingresos prendas: CRC {reporte.TotalPrendas:N2}; transacciones: {reporte.Transacciones}; unidades: {reporte.UnidadesVendidas}");
            lineasPdf.AddRange(reporte.VentasDiarias.Select(venta => $"{venta.Fecha:yyyy-MM-dd}: {venta.Pedidos} pedidos, CRC {venta.Total:N2}"));
            lineasPdf.AddRange(reporte.ProductosMasVendidos.Select(producto => $"Mas vendido: {producto.Producto} ({producto.Marca}) - {producto.Unidades} unidades"));
            lineasPdf.AddRange(reporte.ProductosMenosVendidos.Select(producto => $"Menos vendido: {producto.Producto} ({producto.Marca}) - {producto.Unidades} unidades"));
        }
        else if (tipo == "productos")
        {
            var productos = (await inventario.ListarProductosAsync(marcaId, null, null)).ToList();
            reporteProductos = await compra.ObtenerReporteVentasAsync(desdeFecha, hastaFecha, marcaId);
            encabezados.Add(["ID", "Marca", "Categoría", "Producto", "Precio CRC", "Precio anterior CRC", "Publicado", "Exclusivo"]);
            detalle.AddRange(productos.Select(producto => new[] { producto.ProductoId.ToString(), producto.Marca, producto.Categoria, producto.Nombre, producto.Precio.ToString("N2"), producto.PrecioAnterior?.ToString("N2") ?? "", producto.Publicado ? "Sí" : "No", producto.Exclusivo ? "Sí" : "No" }));
            lineasPdf.AddRange(productos.Select(producto => $"{producto.Marca} - {producto.Nombre}: CRC {producto.Precio:N2}; {(producto.Publicado ? "publicado" : "borrador")}"));
            lineasPdf.AddRange(reporteProductos.ProductosMasVendidos.Select(producto => $"Mas vendido: {producto.Producto} ({producto.Marca}) - {producto.Unidades} unidades"));
            lineasPdf.AddRange(reporteProductos.ProductosMenosVendidos.Select(producto => $"Menos vendido: {producto.Producto} ({producto.Marca}) - {producto.Unidades} unidades"));
        }
        else if (tipo == "inventario")
        {
            encabezados.Add(["Producto", "Marca", "Talla", "Color", "Stock", "Mínimo"]);
            foreach (var fila in await inventario.ListarExistenciasAsync(marcaId))
            {
                detalle.Add([fila.Producto, fila.Marca, fila.Talla, fila.Color, fila.Stock.ToString(), fila.StockMinimo.ToString()]);
                lineasPdf.Add($"{fila.Producto} {fila.Talla}/{fila.Color}: stock {fila.Stock}, mínimo {fila.StockMinimo}");
            }
        }
        else if (tipo == "clientes")
        {
            var pagina = 1;
            var clientes = new List<ClienteAdministrativo>();
            (IEnumerable<ClienteAdministrativo> Clientes, int Total) resultado;
            do
            {
                resultado = await cuentas.ListarClientesAdministrativosAsync(null, pagina, 100, "todos");
                clientes.AddRange(resultado.Clientes);
                pagina++;
            } while (resultado.Clientes.Any() && clientes.Count < resultado.Total);
            clientesExport = clientes;
            var ahoraUtc = DateTime.UtcNow;
            var nuevos = clientes.Count(cliente => cliente.CreadoEn >= ahoraUtc.AddDays(-30));
            var frecuentes = clientes.Count(cliente => cliente.PedidosAprobados12Meses >= 3);
            var inactivos = clientes.Count(cliente => cliente.UltimoPedidoEn is null || cliente.UltimoPedidoEn < ahoraUtc.AddDays(-180));
            lineasPdf.Add($"Clientes nuevos (30 dias): {nuevos}; frecuentes (3+ compras/12 meses): {frecuentes}; inactivos (180 dias): {inactivos}");
            encabezados.Add(["ID", "Nombre", "Correo", "Teléfono", "Pedidos", "Aprobados últimos 12 meses", "Gastado CRC", "Última compra", "Cuenta"]);
            detalle.AddRange(clientes.Select(cliente => new[] { cliente.UsuarioId.ToString(), cliente.Nombre, cliente.Correo, cliente.Telefono, cliente.PedidosCount.ToString(), cliente.PedidosAprobados12Meses.ToString(), cliente.Gastado.ToString("N2"), cliente.UltimoPedidoEn?.ToString("yyyy-MM-dd") ?? "Sin compras", cliente.Suspendida ? "Suspendida" : "Activa" }));
            lineasPdf.AddRange(clientes.Select(cliente => $"{cliente.Nombre}, {cliente.Correo}; pedidos {cliente.PedidosCount}; gastado CRC {cliente.Gastado:N2}"));
        }

        else throw new ArgumentException("Tipo de reporte inválido.", nameof(tipo));

        if (formato == "pdf")
            return new(SimplePdfReport.Create($"Reporte de {tipo}", lineasPdf), "application/pdf", $"reporte-{tipo}.pdf");

        using var workbook = new XLWorkbook();
        var hoja = workbook.Worksheets.Add(tipo);
        var tabla = new DataTable(tipo);
        foreach (var encabezado in encabezados[0]) tabla.Columns.Add(encabezado);
        foreach (var fila in detalle) tabla.Rows.Add(fila.Cast<object>().ToArray());
        hoja.Cell(1, 1).InsertTable(tabla);
        hoja.Columns().AdjustToContents();
        if (clientesExport is not null)
        {
            var resumenClientes = workbook.Worksheets.Add("Resumen");
            var tablaResumenClientes = new DataTable("Resumen");
            tablaResumenClientes.Columns.Add("Segmento");
            tablaResumenClientes.Columns.Add("Cantidad");
            var ahoraUtc = DateTime.UtcNow;
            tablaResumenClientes.Rows.Add("Nuevos (30 días)", clientesExport.Count(cliente => cliente.CreadoEn >= ahoraUtc.AddDays(-30)));
            tablaResumenClientes.Rows.Add("Frecuentes (3+ compras en 12 meses)", clientesExport.Count(cliente => cliente.PedidosAprobados12Meses >= 3));
            tablaResumenClientes.Rows.Add("Inactivos (180 días sin compra aprobada)", clientesExport.Count(cliente => cliente.UltimoPedidoEn is null || cliente.UltimoPedidoEn < ahoraUtc.AddDays(-180)));
            resumenClientes.Cell(1, 1).InsertTable(tablaResumenClientes);
            resumenClientes.Columns().AdjustToContents();
        }
        if (reporteProductos is not null)
        {
            var masVendidos = workbook.Worksheets.Add("Mas vendidos");
            var menosVendidos = workbook.Worksheets.Add("Menos vendidos");
            var tablaMasVendidos = new DataTable("Mas vendidos");
            var tablaMenosVendidos = new DataTable("Menos vendidos");
            foreach (var tablaRanking in new[] { tablaMasVendidos, tablaMenosVendidos })
            {
                tablaRanking.Columns.Add("Producto");
                tablaRanking.Columns.Add("Marca");
                tablaRanking.Columns.Add("Unidades");
                tablaRanking.Columns.Add("Ingresos CRC");
            }
            foreach (var item in reporteProductos.ProductosMasVendidos)
                tablaMasVendidos.Rows.Add(item.Producto, item.Marca, item.Unidades, item.Total);
            foreach (var item in reporteProductos.ProductosMenosVendidos)
                tablaMenosVendidos.Rows.Add(item.Producto, item.Marca, item.Unidades, item.Total);
            masVendidos.Cell(1, 1).InsertTable(tablaMasVendidos);
            menosVendidos.Cell(1, 1).InsertTable(tablaMenosVendidos);
            masVendidos.Columns().AdjustToContents();
            menosVendidos.Columns().AdjustToContents();
        }
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return new(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"reporte-{tipo}.xlsx");
    }
}
