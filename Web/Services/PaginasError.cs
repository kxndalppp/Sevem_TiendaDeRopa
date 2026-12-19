using Microsoft.AspNetCore.Diagnostics;

namespace Web.Services;

public sealed class PaginasError : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (!EsPagina(context.Request)) return false;
        await Mostrar(context, context.Response.StatusCode);
        return true;
    }

    public static bool EsPagina(HttpRequest request) =>
        !HttpMethods.IsHead(request.Method) &&
        request.Headers.Accept.Any(a => a?.Contains("text/html", StringComparison.OrdinalIgnoreCase) == true) &&
        !request.Headers.ContainsKey("X-Carrito") &&
        (!request.Headers.ContainsKey("Sec-Fetch-Dest") || request.Headers["Sec-Fetch-Dest"] == "document");

    public static Task Mostrar(HttpContext context, int codigo)
    {
        var (titulo, mensaje) = codigo switch
        {
            400 => ("Revisá la solicitud", "El formulario pudo haber vencido. Abrí la página de nuevo para continuar."),
            401 => ("Iniciá sesión", "Entrá con tu cuenta para continuar."),
            403 => ("Acceso restringido", "Tu cuenta no tiene permiso para abrir esta página."),
            404 or 410 => ("Fuera de colección", "No encontramos esta página. El enlace puede haber cambiado o la prenda ya no está disponible."),
            413 => ("Archivo demasiado grande", "Volvé al formulario y elegí un archivo más liviano."),
            429 => ("Hagamos una pausa", "Hay demasiadas solicitudes. Esperá un momento antes de volver a intentarlo."),
            >= 500 when HttpMethods.IsPost(context.Request.Method) =>
                ("No pudimos confirmar la operación", "Si estabas comprando, revisá tus pedidos o contactanos antes de volver a enviar la solicitud."),
            >= 500 => ("Volvemos en un momento", "Tuvimos un problema al cargar la página. Intentá de nuevo en unos minutos."),
            _ => ("No pudimos abrir la página", "Volvé al inicio para seguir explorando la tienda.")
        };
        var (ruta, accion) = codigo switch
        {
            401 or 403 => ("/Cuenta/Ingresar", "Iniciar sesión"),
            >= 500 when HttpMethods.IsPost(context.Request.Method) => ("/Cuenta/Pedidos", "Mis pedidos"),
            _ => ("/#catalogo", "Ver colección")
        };
        context.Response.StatusCode = codigo;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";
        return context.Response.WriteAsync($"""
            <!doctype html>
            <html lang="es"><head>
            <meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
            <meta name="robots" content="noindex,nofollow"><title>{codigo} · RAGESHIT</title>
            <link rel="stylesheet" href="/css/experiencia.css">
            </head><body class="rs-error">
            <header><a href="/">RAGESHIT</a><span>EST. 26 / CR</span></header>
            <main>
              <div class="rs-code" aria-label="Error {codigo}">{codigo}<img src="/img/hero/face.webp" alt=""></div>
              <div><h1>{titulo}</h1><p>{mensaje}</p>
              <nav><a href="{ruta}">{accion} ↗</a><a href="/Catalogo/Ayuda">Ayuda</a></nav></div>
            </main>
            </body></html>
            """, context.RequestAborted);
    }
}
