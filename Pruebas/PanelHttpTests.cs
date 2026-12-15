using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.Data.SqlClient;
using Xunit;
using Dapper;
using OtpNet;
using System.Text.Json;

public sealed partial class ReservasTests
{
    [Fact]
    public async Task RelacionadosExcluyeAgotados()
    {
        var catalogo = new AccesoADatos.CatalogoDA(conexion);
        await db.ExecuteAsync("UPDATE dbo.Productos SET MarcaId=(SELECT MarcaId FROM dbo.Productos WHERE ProductoId=1),Publicado=1 WHERE ProductoId=2");
        Assert.Contains(await catalogo.ListarRelacionados(1,12), p=>p.ProductoId==2);
        await db.ExecuteAsync("UPDATE dbo.Variantes SET Stock=0 WHERE ProductoId=2");
        Assert.DoesNotContain(await catalogo.ListarRelacionados(1,12), p=>p.ProductoId==2);
    }

    [Fact]
    public async Task PanelConSesionRealYBaseAislada()
    {
        var destino = new SqlConnectionStringBuilder(conexion);
        Assert.Equal(nombre, destino.InitialCatalog);
        Assert.StartsWith("RageshitPruebas_", nombre);
        var opciones = new ProcessStartInfo("dotnet", "Web.dll --urls http://127.0.0.1:0")
        {
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        opciones.Environment["ConnectionStrings__Tienda"] = conexion;
        opciones.Environment["ASPNETCORE_ENVIRONMENT"] = "Testing";
        opciones.Environment["DOTNET_ENVIRONMENT"] = "Testing";
        opciones.Environment["BlobStorage__ConnectionString"] = "";
        opciones.Environment["Email__SmtpHost"] = "";
        using var proceso = new Process { StartInfo = opciones };
        var direccion = new TaskCompletionSource<Uri>(TaskCreationOptions.RunContinuationsAsynchronously);
        proceso.OutputDataReceived += (_, e) =>
        {
            var url = Regex.Match(e.Data ?? "", @"Now listening on: (http://127\.0\.0\.1:\d+)");
            if (url.Success) direccion.TrySetResult(new Uri(url.Groups[1].Value));
        };
        proceso.Start();
        try
        {
            proceso.BeginOutputReadLine();
            proceso.BeginErrorReadLine();
            var cookies = new CookieContainer();
            using var cliente = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false, CookieContainer = cookies })
            {
                BaseAddress = await direccion.Task.WaitAsync(TimeSpan.FromSeconds(25))
            };
            using var beneficios = await cliente.GetAsync("/Beneficios");
            Assert.Equal(HttpStatusCode.Redirect, beneficios.StatusCode);
            Assert.Equal("/Cuenta/Ingresar?returnUrl=%2FBeneficios", beneficios.Headers.Location?.OriginalString);
            await db.ExecuteAsync("""
                INSERT dbo.ProductoImagenes(ProductoId,Url,Orden) VALUES
                (2,'/img/hero/rag-tee-blanca.webp',2),(2,'/img/hero/rag-tee-negra.webp',1);
                """);
            var tienda = await cliente.GetStringAsync("/");
            Assert.Contains("class=\"rs-card\"",tienda);
            Assert.Contains("Foto 2 de 2",tienda);
            Assert.True(tienda.IndexOf("rag-tee-negra.webp\" alt=\"Camiseta de prueba",StringComparison.Ordinal) >= 0);
            Assert.Contains("RAGESHIT",tienda);
            Assert.DoesNotContain("Todas las marcas",tienda);
            Assert.Single(Regex.Matches(tienda,"data-logo=").Cast<Match>());
            Assert.Contains("data-logo=\"rag\"",tienda);
            Assert.Contains("data-scene",tienda);
            Assert.Contains("/js/hero.js",tienda);
            Assert.Single(Regex.Matches(tienda,"id=\"rage-title\"").Cast<Match>());
            var robots = await cliente.GetStringAsync("/robots.txt");
            Assert.Contains($"Sitemap: {cliente.BaseAddress}sitemap.xml", robots);
            var mapa = System.Xml.Linq.XDocument.Parse(await cliente.GetStringAsync("/sitemap.xml"));
            var rutas = mapa.Descendants().Where(e => e.Name.LocalName == "loc").Select(e => e.Value).ToList();
            var producto = $"{cliente.BaseAddress}producto/1/prenda-vintage-de-prueba";
            Assert.Contains(producto, rutas);
            foreach (var url in rutas)
            {
                Assert.Equal(cliente.BaseAddress.Authority, new Uri(url).Authority);
                using var respuesta = await cliente.GetAsync(url);
                Assert.True(respuesta.IsSuccessStatusCode, $"{url}: {respuesta.StatusCode}");
            }
            var anterior = await cliente.GetStringAsync("/Compra/Producto/1");
            var filtrado = await cliente.GetStringAsync("/?talla=M&color=Azul&orden=precio-menor");
            Assert.Contains("browse-chips",filtrado);
            Assert.Contains("color=Azul&amp;orden=precio-menor#catalogo",filtrado);
            Assert.DoesNotContain("bestsellers-section",filtrado);
            Assert.Single(Regex.Matches(filtrado,"id=\"smart-suggestions\"").Cast<Match>());
            var rapida = await cliente.GetStringAsync("/Compra/VistaRapida/1");
            Assert.Contains("name=\"varianteId\"", rapida);
            Assert.Contains("__RequestVerificationToken", rapida);
            Assert.DoesNotContain("<html", rapida);
            using var inexistente = await cliente.GetAsync("/Compra/VistaRapida/2147483647");
            Assert.Equal(HttpStatusCode.NotFound,inexistente.StatusCode);
            Assert.Contains("id=\"studio-sheet\"", anterior);
            Assert.Contains("id=\"guia-prenda\"", anterior);
            Assert.Contains("id=\"medidas-prenda\"", anterior);
            foreach (var seccionPrenda in new[] { "informacion", "tallas", "opiniones", "compartir" })
                Assert.Contains($"data-content=\"{seccionPrenda}\"", anterior);
            Assert.DoesNotContain("product-detail-card", anterior);
            Assert.Contains($"rel=\"canonical\" href=\"{producto}\"", anterior);
            Assert.Contains("\"@type\":\"Product\"", await cliente.GetStringAsync(producto));
            async Task<string> Token(string ruta)
            {
                var html = await cliente.GetStringAsync(ruta);
                var token = Regex.Match(html, """name="__RequestVerificationToken"[^>]*value="([^"]+)""").Groups[1].Value;
                Assert.NotEmpty(token);
                return token;
            }
            async Task Enviar(string ruta, string origen, Dictionary<string, string> datos, HttpStatusCode esperado)
            {
                datos["__RequestVerificationToken"] = await Token(origen);
                using var respuesta = await cliente.PostAsync(ruta, new FormUrlEncodedContent(datos));
                Assert.Equal(esperado, respuesta.StatusCode);
            }
            foreach (var ruta in new[] { "/Admin/Panel", "/Inventario", "/Rentabilidad", "/Pedidos", "/Caja", "/ContenidoAdmin", "/Promociones", "/Abastecimiento/Compras", "/Auditoria" })
            {
                using var anonimo = await cliente.GetAsync(ruta);
                Assert.Equal(HttpStatusCode.Redirect, anonimo.StatusCode);
                Assert.EndsWith("/Admin/Login", anonimo.Headers.Location?.ToString());
            }
            var clave = Guid.NewGuid().ToString("N") + "aA!3";
            const string correo = "admin@example.org";
            await Enviar("/Compra/Agregar",producto,new() { ["varianteId"]="1", ["cantidad"]="1" },HttpStatusCode.Redirect);
            var cesta = await cliente.GetStringAsync("/Compra/Carrito");
            Assert.Single(Regex.Matches(cesta,"id=\"sv-confirm\"").Cast<Match>());
            Assert.Contains("data-accept=\"Quitar del carrito\"",cesta);
            Assert.Contains("data-kind=\"success\"",cesta);
            Assert.Contains("Prenda agregada al carrito.",cesta);
            Assert.Contains("bag-item", await cliente.GetStringAsync("/Compra/ResumenCarrito"));
            using var ajuste = new HttpRequestMessage(HttpMethod.Post,"/Compra/ActualizarCantidad");
            ajuste.Headers.Add("X-Carrito","parcial");
            ajuste.Content = new FormUrlEncodedContent(new Dictionary<string,string>{
                ["varianteId"]="1",["cantidad"]="1",["__RequestVerificationToken"]=await Token("/Compra/Carrito")
            });
            using var actualizado = await cliente.SendAsync(ajuste);
            Assert.Equal(HttpStatusCode.OK,actualizado.StatusCode);
            var fragmento = await actualizado.Content.ReadAsStringAsync();
            Assert.Contains("cart-lines",fragmento);
            Assert.DoesNotContain("<body",fragmento);
            Assert.DoesNotContain("Prenda agregada al carrito.",await cliente.GetStringAsync("/Compra/Carrito"));
            await Enviar("/Compra/Quitar","/Compra/Carrito",new(){ ["varianteId"]="1" },HttpStatusCode.Redirect);
            Assert.Contains("Prenda quitada del carrito.",await cliente.GetStringAsync("/Compra/Carrito"));
            using var retomar = await cliente.GetAsync("/Cuenta/RetomarCarrito");
            Assert.Equal(HttpStatusCode.Redirect,retomar.StatusCode);
            Assert.Contains("/Cuenta/Ingresar?returnUrl=/Cuenta/RetomarCarrito",
                Uri.UnescapeDataString(retomar.Headers.Location!.OriginalString));
            await Enviar("/Admin/Configurar", "/Admin/Configurar", new()
            {
                ["Nombre"]="Prueba", ["Correo"]=correo, ["Password"]=clave, ["ConfirmarPassword"]=clave
            }, HttpStatusCode.Redirect);
            await Enviar("/Admin/Login", "/Admin/Login", new() { ["Correo"]=correo, ["Password"]=clave }, HttpStatusCode.Redirect);
            var panel = await cliente.GetStringAsync("/Admin/Panel");
            foreach (var route in new[]{"/Rentabilidad/Egresos","/Accesos/Personal","/Auditoria/Registro","/Seguridad/Cuenta"})
            {
                var pantalla = await cliente.GetStringAsync(route);
                Assert.Contains("ap-tools",pantalla);
                Assert.Contains("id=\"sv-confirm\"",pantalla);
            }
            Assert.Contains("href=\"/Rentabilidad/Informe\"",panel);
            Assert.Contains("id=\"ap-search\"",panel);
            Assert.Contains("id=\"ap-export\"",panel);
            var informe = await cliente.GetStringAsync("/Rentabilidad/Informe?marcaId=2");
            Assert.Contains("selected=\"selected\" value=\"2\"",informe);
            Assert.Contains("marcaId=2",informe);
            Assert.DoesNotContain("class=\"metric-label\">Gastos",informe);
            Assert.Contains("class=\"metric-label\">Gastos",await cliente.GetStringAsync("/Rentabilidad/Informe"));
            var etiqueta = await cliente.GetByteArrayAsync("/Codigos/Etiqueta?varianteId=1&formato=qr");
            Assert.Equal("image/png", Web.Services.ImagenSubida.Validar(etiqueta).Tipo);
            Assert.Contains("\"disponible\":true",await cliente.GetStringAsync("/Codigos/Consultar?codigo=SV0000000001"));
            Assert.Contains("href=\"/Inventario\"", panel);
            Assert.Contains("id=\"sv-toasts\"",panel);
            Assert.Contains("id=\"sv-confirm\"",panel);
            Assert.DoesNotContain("return confirm(",panel);
            foreach (var ruta in new[] { "/Inventario", "/Inventario/Crear", "/Inventario/Editar/1",
                         "/Inventario/Variantes/1", "/Admin/Ventas", "/Pedidos", "/Caja", "/ContenidoAdmin", "/Promociones",
                         "/Admin/Clientes", "/Admin/Segmentos", "/Admin/Exportar?tipo=clientes&formato=xlsx" })
            {
                using var pagina = await cliente.GetAsync(ruta);
                Assert.True(pagina.IsSuccessStatusCode, $"{ruta}: {pagina.StatusCode}");
            }
            using var denegada = await cliente.PostAsync("/Rentabilidad/Costo", new FormUrlEncodedContent([]));
            Assert.Equal(HttpStatusCode.BadRequest, denegada.StatusCode);
            await Enviar("/Rentabilidad/Costo", "/Admin/Panel", new() { ["productoId"]="1", ["costo"]="5000" }, HttpStatusCode.NoContent);
            Assert.Contains("\"costoAdquisicion\":5000", await cliente.GetStringAsync("/Rentabilidad/Historial?productoId=1"));
            Assert.Contains("id=\"ap-cost\"",await cliente.GetStringAsync("/Inventario"));
            await Enviar("/Rentabilidad/Costo","/Inventario",new(){["productoId"]="1",["costo"]="1,000"},HttpStatusCode.BadRequest);
            await Enviar("/Rentabilidad/Costo","/Inventario",new(){["productoId"]="1",["costo"]="5000,00"},HttpStatusCode.NoContent);
            await Enviar("/Rentabilidad/RegistrarGasto", "/Admin/Panel", new()
            {
                ["IntentoId"]=Guid.NewGuid().ToString(), ["Fecha"]="2025-04-05", ["Monto"]="1200",
                ["Categoria"]="Local", ["Descripcion"]="Agua"
            }, HttpStatusCode.OK);
            Assert.Contains("\"resultadoOperativo\":-1200", await cliente.GetStringAsync("/Rentabilidad?desde=2025-04-05&hasta=2025-04-05"));
            await Enviar("/Rentabilidad/RegistrarGasto","/Rentabilidad/Egresos",new(){
                ["IntentoId"]=Guid.NewGuid().ToString(),["Fecha"]="2025-04-06",["Monto"]="1250.25",
                ["Categoria"]="Servicios",["Descripcion"]="Gasto decimal"
            },HttpStatusCode.OK);
            Assert.Contains("\"resultadoOperativo\":-1250.25",await cliente.GetStringAsync("/Rentabilidad?desde=2025-04-06&hasta=2025-04-06"));
            var excel = await cliente.GetByteArrayAsync("/Admin/Exportar?tipo=inventario&formato=xlsx");
            using var libro = new XLWorkbook(new MemoryStream(excel));
            Assert.Equal(3, libro.Worksheet(1).RowsUsed().Count());
            var pdf = await cliente.GetByteArrayAsync("/Admin/Exportar?tipo=inventario&formato=pdf");
            Assert.True(pdf.AsSpan().StartsWith("%PDF"u8));
            await Enviar("/Abastecimiento/GuardarProveedor", "/Admin/Panel", new()
            {
                ["nombre"]="Telas", ["activo"]="true"
            }, HttpStatusCode.OK);
            cliente.DefaultRequestHeaders.Add("RequestVerificationToken", await Token("/Admin/Panel"));
            await Enviar("/Promociones/Crear","/Admin/Panel",new()
            {
                ["Nuevo.Codigo"]="VIP-1", ["Nuevo.Tipo"]="Porcentaje", ["Nuevo.Valor"]="10", ["Nuevo.LimiteUsos"]="5"
            },HttpStatusCode.Redirect);
            var promoId = await db.QuerySingleAsync<int>("SELECT CuponId FROM dbo.Cupones WHERE Codigo='VIP-1' AND LimiteUsos=5");
            var rutaPromo = $"/Promociones/GuardarReglas?cuponId={promoId}";
            Assert.Equal(HttpStatusCode.NoContent,(await cliente.PostAsJsonAsync(rutaPromo,new
            {
                validoHasta="2030-01-01", limiteUsos=2, limitePorCliente=(int?)null, primeraCompra=true, destinatarioId=(int?)null
            })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,(await cliente.PostAsJsonAsync(rutaPromo,new {limiteUsos=5})).StatusCode);
            var promos = await cliente.GetFromJsonAsync<JsonElement>("/Promociones/Reglas");
            Assert.Equal(2,promos.EnumerateArray().Single(p=>p.GetProperty("codigo").GetString()=="VIP-1").GetProperty("limiteUsos").GetInt32());
            var vistaCupon = await cliente.GetStringAsync("/Promociones");
            Assert.Contains($"id=\"rules-{promoId}\"",vistaCupon);
            Assert.Contains("value=\"2030-01-01\"",vistaCupon);
            using var recepcion = await cliente.PostAsJsonAsync("/Abastecimiento/Recibir",
                new { proveedorId=1, referencia="F-1", lineas=new[] { new { varianteId=2, cantidad=2, costoUnitario=3000 } } });
            Assert.Equal(HttpStatusCode.OK, recepcion.StatusCode);
            Assert.Contains("\"total\":6000", await cliente.GetStringAsync("/Abastecimiento/Compras"));
            using var incompleta = await cliente.PostAsJsonAsync("/Abastecimiento/Recibir",
                new { proveedorId=1, referencia="F-2", lineas=new[] { new { varianteId=2, cantidad=2 } } });
            Assert.Equal(HttpStatusCode.BadRequest, incompleta.StatusCode);
            const string pos = "/Inventario/VentaPresencial";
            var formulario = await cliente.GetStringAsync(pos);
            var intento = Regex.Match(formulario, """name="IntentoId"[^>]*value="([0-9a-fA-F-]+)""").Groups[1].Value;
            Assert.True(Guid.TryParse(intento, out _));
            var venta = new Dictionary<string, string>
            {
                ["IntentoId"] = intento, ["MetodoPago"]="SINPE", ["Items[0].VarianteId"]="1", ["Items[0].Cantidad"]="1"
            };
            await Enviar(pos,pos,venta,HttpStatusCode.Redirect);
            await Enviar(pos,pos,venta,HttpStatusCode.Redirect);
            Assert.Equal(0, await Stock());
            const string exportar = "/Admin/Exportar?tipo=rentabilidad&formato=";
            using var reporte = new XLWorkbook(new MemoryStream(await cliente.GetByteArrayAsync(exportar+"xlsx")));
            Assert.Equal(7000d,reporte.Worksheet("Ventas").Cell("I2").GetDouble());
            Assert.Equal("N/D",reporte.Worksheet("Ventas").Cell("J3").GetString());
            Assert.True((await cliente.GetByteArrayAsync(exportar+"pdf")).AsSpan().StartsWith("%PDF"u8));
            Assert.Contains("\"disponible\":false",await cliente.GetStringAsync("/Codigos/Consultar?codigo=SV0000000001"));
            var auditoria = await cliente.GetStringAsync("/Auditoria");
            Assert.Contains("\"accion\":\"Exportar\"", auditoria);
            Assert.Contains("\"accion\":\"RegistrarGasto\"", auditoria);
            Assert.Contains("\"estadoHttp\":400", auditoria);
            Assert.DoesNotContain(clave, auditoria);
            Assert.DoesNotContain(correo, auditoria);
            Assert.DoesNotContain("F-1", auditoria);
            Assert.DoesNotContain(intento, auditoria);
            Assert.Equal("[]", await cliente.GetStringAsync("/Auditoria?antesDe=1"));
            Assert.Contains("Propietario", await cliente.GetStringAsync("/Accesos"));
            var empleado = await db.ExecuteScalarAsync<int>("""
                INSERT dbo.Usuarios(Nombre,Correo,PasswordHash,Rol)
                VALUES ('Empleado','equipo@example.org','sin-acceso','Admin');
                DECLARE @id int=SCOPE_IDENTITY();
                INSERT dbo.PerfilesPanel(UsuarioId,Perfil) VALUES (@id,'Administrador');
                SELECT @id;
                """);
            await Enviar("/Accesos/Asignar","/Admin/Panel",new()
            {
                ["usuarioId"]=empleado.ToString(), ["perfil"]="Vendedor", ["concedidos"]="Caja", ["denegados"]="Codigos"
            },HttpStatusCode.NoContent);
            var perfil = await new AccesoADatos.AccesosPanelDA(conexion).BuscarAsync(empleado);
            Assert.True(LogicaDeNegocio.AccesosPanel.Permite(perfil,"Caja"));
            Assert.False(LogicaDeNegocio.AccesosPanel.Permite(perfil,"Codigos"));
            await db.ExecuteAsync("UPDATE dbo.PerfilesPanel SET Perfil='Administrador' WHERE Perfil='Propietario'");
            Assert.Equal(HttpStatusCode.Forbidden,(await cliente.GetAsync("/Accesos")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,(await cliente.GetAsync("/Accesos/Personal")).StatusCode);
            await db.ExecuteAsync("UPDATE dbo.PerfilesPanel SET Perfil='Vendedor',Concedidos='Reportes' WHERE Perfil='Administrador'");
            foreach (var restringida in new[] { "/Admin/Panel","/Caja","/Rentabilidad","/Auditoria","/Inventario",
                "/Admin/Exportar?tipo=clientes&formato=xlsx","/Admin/Exportar?tipo=rentabilidad&formato=pdf" })
                Assert.Equal(HttpStatusCode.Forbidden,(await cliente.GetAsync(restringida)).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await cliente.GetAsync(pos)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,(await cliente.GetAsync("/Rentabilidad/Informe")).StatusCode);
            await db.ExecuteAsync("UPDATE dbo.PerfilesPanel SET Concedidos='Resumen'");
            var limitado = await cliente.GetStringAsync("/Admin/Panel");
            Assert.Contains("href=\"/Inventario/VentaPresencial\"",limitado);
            Assert.DoesNotContain("href=\"/Inventario\"",limitado);
            Assert.DoesNotContain("id=\"ap-export\"",limitado);
            Assert.DoesNotContain("href=\"/Rentabilidad/Informe\"",limitado);
            Assert.DoesNotContain("reservations-panel",limitado);
            Assert.DoesNotContain("/Auditoria/Registro",limitado);
            Assert.Contains("/Seguridad/Cuenta",limitado);
            await db.ExecuteAsync("UPDATE dbo.PerfilesPanel SET Concedidos='Inventario'");
            Assert.DoesNotContain("id=\"ap-cost\"",await cliente.GetStringAsync("/Inventario"));
            await db.ExecuteAsync("UPDATE dbo.PerfilesPanel SET Concedidos='Reportes'");
            await db.ExecuteAsync("UPDATE dbo.PerfilesPanel SET Denegados='Venta'");
            Assert.Equal(HttpStatusCode.Forbidden,(await cliente.GetAsync(pos)).StatusCode);
            cliente.DefaultRequestHeaders.Remove("RequestVerificationToken");
            await db.ExecuteAsync("UPDATE dbo.PerfilesPanel SET Perfil='Administrador',Denegados='' WHERE UsuarioId<>@empleado",new { empleado });
            async Task<JsonDocument> Seguridad(string ruta, string? codigo = null)
            {
                var campos = new Dictionary<string,string> { ["password"]=clave,
                    ["__RequestVerificationToken"]=await Token("/Admin/Panel") };
                if (codigo is not null) campos["codigo"]=codigo;
                using var respuesta = await cliente.PostAsync(ruta,new FormUrlEncodedContent(campos));
                respuesta.EnsureSuccessStatusCode();
                Assert.True(respuesta.Headers.CacheControl?.NoStore);
                return JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            }
            using var alta = await Seguridad("/Seguridad/Iniciar");
            var sesionAnterior = cookies.GetCookieHeader(cliente.BaseAddress);
            var secreto = alta.RootElement.GetProperty("clave").GetString()!;
            var totp = new Totp(Base32Encoding.ToBytes(secreto));
            Assert.Contains("\"activo\":false",await cliente.GetStringAsync("/Seguridad/Estado"));
            using var confirmacion = await Seguridad("/Seguridad/Confirmar",totp.ComputeTotp());
            var codigos = confirmacion.RootElement.GetProperty("codigosRecuperacion");
            Assert.Equal(10,codigos.GetArrayLength());
            using var anteriorAlAlta = new HttpClient(new HttpClientHandler { AllowAutoRedirect=false, UseCookies=false, UseProxy=false })
                { BaseAddress=cliente.BaseAddress };
            anteriorAlAlta.DefaultRequestHeaders.Add("Cookie",sesionAnterior);
            Assert.Equal(HttpStatusCode.Forbidden,(await anteriorAlAlta.GetAsync("/Admin/Panel")).StatusCode);
            await db.ExecuteAsync("""
                DECLARE @i int=1;
                WHILE @i<=25
                BEGIN
                    INSERT dbo.Productos(MarcaId,CategoriaId,Nombre,Precio,Publicado)
                    SELECT 2,CategoriaId,CONCAT('SerieFiltro ',@i),5000+@i,1 FROM dbo.Productos WHERE ProductoId=1;
                    INSERT dbo.Variantes(ProductoId,Talla,Color,Stock) VALUES(SCOPE_IDENTITY(),'M','Azul',1);
                    SET @i+=1;
                END
                """);
            var primera = await cliente.GetStringAsync("/?q=SerieFiltro&talla=M&color=Azul&orden=precio-menor");
            var enlace = WebUtility.HtmlDecode(Regex.Match(primera, "href=\"([^\"]+)\"[^>]*>Siguiente</a>").Groups[1].Value);
            Assert.Contains("pagina=2",enlace);
            Assert.Contains("talla=M",enlace);
            Assert.Contains("color=Azul",enlace);
            Assert.Contains("orden=precio-menor",enlace);
            Assert.EndsWith("#catalogo",enlace);
            Assert.Contains("SerieFiltro 25",await cliente.GetStringAsync(enlace));
            Assert.Equal(HttpStatusCode.Redirect,(await cliente.GetAsync("/Admin/Panel")).StatusCode);
            var ingreso = new Dictionary<string,string> { ["Correo"]=correo, ["Password"]=clave };
            await Enviar("/Admin/Login","/Admin/Login",ingreso,HttpStatusCode.Unauthorized);
            Assert.Equal(HttpStatusCode.Redirect,(await cliente.GetAsync("/Admin/Panel")).StatusCode);
            ingreso["Codigo"]=totp.ComputeTotp(DateTime.UtcNow.AddSeconds(30));
            await Enviar("/Admin/Login","/Admin/Login",ingreso,HttpStatusCode.Redirect);
            Assert.Contains("\"activo\":true",await cliente.GetStringAsync("/Seguridad/Estado"));
            await Enviar("/Admin/CerrarSesion","/Admin/Panel",new(),HttpStatusCode.Redirect);
            await Enviar("/Admin/Login","/Admin/Login",ingreso,HttpStatusCode.Unauthorized);
            ingreso["Codigo"]=codigos[0].GetString()!;
            await Enviar("/Admin/Login","/Admin/Login",ingreso,HttpStatusCode.Redirect);
            Assert.Contains("\"codigosRestantes\":9",await cliente.GetStringAsync("/Seguridad/Estado"));
            await Enviar("/Seguridad/Desactivar","/Admin/Panel",new()
            {
                ["password"]=clave, ["codigo"]=codigos[0].GetString()!
            },HttpStatusCode.Unauthorized);
            await Enviar("/Seguridad/Desactivar","/Admin/Panel",new()
            {
                ["password"]=clave, ["codigo"]=codigos[1].GetString()!
            },HttpStatusCode.NoContent);
            Assert.Equal(0,await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.RecuperacionPanel"));
            Assert.Equal(HttpStatusCode.Forbidden,(await anteriorAlAlta.GetAsync("/Admin/Panel")).StatusCode);
            foreach (Cookie cookie in cookies.GetAllCookies()) cookie.Expired = true;
            await Enviar("/Cuenta/Registro","/Cuenta/Registro",new()
            {
                ["Nombre"]="Cliente Prueba", ["Correo"]="cuenta@example.org", ["Telefono"]="88888888",
                ["Password"]=clave, ["ConfirmarPassword"]=clave
            },HttpStatusCode.Redirect);
            foreach (var ruta in new[] { "/Cuenta/Pedidos", "/Cuenta/Perfil", "/Cuenta/Direcciones",
                "/Cuenta/Notificaciones", "/Cuenta/Favoritos", "/Beneficios", "/Cuenta/EliminarCuenta" })
            {
                var pagina = await cliente.GetStringAsync(ruta);
                Assert.Contains("class=\"ac-nav\"",pagina);
                Assert.Single(Regex.Matches(pagina,"aria-current=\"page\"").Cast<Match>());
                Assert.Single(Regex.Matches(pagina,"id=\"sv-confirm\"").Cast<Match>());
            }
        }
        finally
        {
            if (!proceso.HasExited) proceso.Kill();
            await proceso.WaitForExitAsync();
        }
    }
}
