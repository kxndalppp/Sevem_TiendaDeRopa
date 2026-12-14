using Abstracciones;
using ClosedXML.Excel;
using Web.Services;

namespace Web.Areas.Admin.Services;

public static class ExportarRentabilidad
{
    public static ArchivoReporte Crear(ReporteRentabilidad reporte, string formato, int? marcaId)
    {
        var inicioAnterior = reporte.Desde.AddDays(-(reporte.Hasta - reporte.Desde).Days - 1);
        var titulo = $"Rentabilidad CRC | {reporte.Desde:yyyy-MM-dd} a {reporte.Hasta:yyyy-MM-dd}";
        var anterior = $"Anterior | {inicioAnterior:yyyy-MM-dd} a {reporte.Desde.AddDays(-1):yyyy-MM-dd}";
        var filtro = marcaId.HasValue ? $"Marca #{marcaId}. Gastos sin distribuir." : "Todas las marcas";
        var inventario = reporte.InventarioActual;
        var filas = new[] { reporte.Total, reporte.PeriodoAnterior }.Concat(reporte.Desglose);
        var resumen = new (string Concepto, decimal? Valor)[]
        {
            ("Gastos operativos", reporte.GastosOperativos),
            ("Resultado operativo", reporte.ResultadoOperativo),
            ("Gastos del período anterior", reporte.GastosAnteriores),
            ("Resultado operativo anterior", reporte.ResultadoOperativoAnterior),
            ("Inventario actual al costo", inventario.ValorAlCosto),
            ("Inventario actual a precio de venta", inventario.ValorDeVenta)
        };
        var nombre = $"rentabilidad-{reporte.Desde:yyyyMMdd}-{reporte.Hasta:yyyyMMdd}";
        if (formato == "pdf")
        {
            static string Valor(decimal? monto) => monto?.ToString("N2") ?? "N/D";
            var lineas = new List<string> { anterior, filtro, "Ingresos de prendas tras descuentos, sin envio.",
                $"Stock actual: {inventario.Unidades}. Unidades sin costo: {inventario.UnidadesSinCosto}.",
                "N/D indica datos incompletos o un indicador que no corresponde." };
            foreach (var (concepto, valor) in resumen) lineas.Add($"{concepto}: {Valor(valor)}");
            foreach (var f in filas)
            {
                lineas.Add("");
                lineas.Add($"{f.Grupo} | {f.Nombre}");
                lineas.Add($"Transacciones: {f.Transacciones} | Unidades: {f.Unidades} | Sin costo: {f.UnidadesSinCosto}");
                lineas.Add($"Ingresos: {Valor(f.Ingresos)} | Costo registrado: {Valor(f.CostoRegistrado)}");
                lineas.Add($"Ganancia bruta: {Valor(f.GananciaBruta)} | Margen (%): {Valor(f.MargenPorcentaje)}");
                lineas.Add($"Ticket promedio: {Valor(f.TicketPromedio)}");
            }
            return new(SimplePdfReport.Create(titulo, lineas.SelectMany(l => l.Length <= 76
                ? new[] { l } : l.Chunk(76).Select(c => new string(c)))), "application/pdf", nombre + ".pdf");
        }
        using var libro = new XLWorkbook();
        var info = libro.AddWorksheet("Resumen");
        info.Cell("A1").Value = titulo;
        info.Cell("A2").Value = anterior;
        info.Cell("A3").Value = filtro;
        info.Cell("A4").Value = "Ingresos de prendas tras descuentos, sin envío.";
        info.Cell("A5").Value = "N/D indica datos incompletos o un indicador que no corresponde.";
        info.Cell("A7").Value = "Unidades en inventario";
        info.Cell("B7").Value = inventario.Unidades;
        info.Cell("A8").Value = "Unidades en inventario sin costo";
        info.Cell("B8").Value = inventario.UnidadesSinCosto;
        static void Importe(IXLCell celda, decimal? valor, bool porcentaje = false)
        {
            if (valor is null) { celda.Value = "N/D"; return; }
            celda.Value = porcentaje ? valor.Value / 100m : valor.Value;
            celda.Style.NumberFormat.Format = porcentaje ? "0.00%" : "#,##0.00";
        }
        var fila = 9;
        foreach (var (concepto, valor) in resumen)
        {
            info.Cell(fila,1).Value = concepto;
            Importe(info.Cell(fila++,2), valor);
        }
        info.Cell("A1").Style.Font.Bold = true;
        info.Columns().AdjustToContents();
        var hoja = libro.AddWorksheet("Ventas");
        string[] columnas = ["Grupo","ID","Nombre","Transacciones","Unidades","Sin costo","Ingresos CRC",
            "Costos registrados CRC","Ganancia bruta CRC","Margen","Ticket promedio CRC"];
        for (int i=0; i<columnas.Length; i++) hoja.Cell(1,i+1).Value = columnas[i];
        fila = 2;
        foreach (var f in filas)
        {
            hoja.Cell(fila,1).Value = f.Grupo;
            if (f.Id.HasValue) hoja.Cell(fila,2).Value = f.Id.Value;
            hoja.Cell(fila,3).Value = f.Nombre;
            hoja.Cell(fila,4).Value = f.Transacciones;
            hoja.Cell(fila,5).Value = f.Unidades;
            hoja.Cell(fila,6).Value = f.UnidadesSinCosto;
            Importe(hoja.Cell(fila,7), f.Ingresos);
            Importe(hoja.Cell(fila,8), f.CostoRegistrado);
            Importe(hoja.Cell(fila,9), f.GananciaBruta);
            Importe(hoja.Cell(fila,10), f.MargenPorcentaje, true);
            Importe(hoja.Cell(fila,11), f.TicketPromedio);
            fila++;
        }
        hoja.RangeUsed()!.CreateTable();
        hoja.SheetView.FreezeRows(1);
        hoja.Columns().AdjustToContents();
        using var salida = new MemoryStream();
        libro.SaveAs(salida);
        return new(salida.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre + ".xlsx");
    }
}
