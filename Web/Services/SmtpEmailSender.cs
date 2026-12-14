using System.Net;
using System.Net.Mail;
using System.Text;

namespace Web.Services;

public interface IEmailSender
{
    bool IsConfigured { get; }
    Uri? PublicBaseUri { get; }
    Task SendAsync(string recipient, string subject, string message);
}

public sealed class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    public Uri? PublicBaseUri
    {
        get
        {
            var value = configuration["Email:PublicBaseUrl"];
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
                || !string.IsNullOrEmpty(uri.UserInfo)
                || !string.IsNullOrEmpty(uri.Query)
                || !string.IsNullOrEmpty(uri.Fragment)
                || uri.AbsolutePath != "/")
                return null;
            return uri;
        }
    }

    private bool? Cifrado => configuration["Email:EnableSsl"] switch
    {
        null => true,
        var valor when bool.TryParse(valor, out var habilitado) => habilitado,
        _ => null
    };

    private bool TransporteValido()
    {
        var usuario = !string.IsNullOrWhiteSpace(configuration["Email:Username"]);
        var clave = !string.IsNullOrWhiteSpace(configuration["Email:Password"]);
        if (usuario != clave) return false;
        if (Cifrado == true) return true;
        var host = configuration["Email:SmtpHost"];
        return Cifrado == false && !usuario &&
            (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
             || (IPAddress.TryParse(host, out var ip) && IPAddress.IsLoopback(ip)));
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(configuration["Email:SmtpHost"])
        && EsDireccionValida(configuration["Email:FromAddress"])
        && PublicBaseUri is not null
        && PuertoValido(configuration["Email:SmtpPort"])
        && TransporteValido();

    public async Task SendAsync(string recipient, string subject, string message)
    {
        var host = configuration["Email:SmtpHost"];
        var fromAddress = configuration["Email:FromAddress"];
        if (!IsConfigured || string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(fromAddress))
            throw new InvalidOperationException("La configuración SMTP o Email:PublicBaseUrl está incompleta o no es válida.");

        var port = int.TryParse(configuration["Email:SmtpPort"], out var configuredPort) ? configuredPort : 587;
        var enableSsl = Cifrado ?? true;
        using var email = new MailMessage
        {
            From = new MailAddress(fromAddress, configuration["Email:FromName"] ?? "Sevem × rag3sh!t"),
            Subject = subject,
            SubjectEncoding = Encoding.UTF8,
            Body = message,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false
        };
        email.To.Add(new MailAddress(recipient));

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = 15000
        };
        var username = configuration["Email:Username"];
        var password = configuration["Email:Password"];
        if (!string.IsNullOrWhiteSpace(username))
            client.Credentials = new NetworkCredential(username, password);

        using var limite = new CancellationTokenSource(TimeSpan.FromMilliseconds(client.Timeout));
        try
        {
            await client.SendMailAsync(email, limite.Token);
        }
        catch (OperationCanceledException ex) when (limite.IsCancellationRequested)
        {
            throw new SmtpException("Se agotó el tiempo de envío del correo.", ex);
        }
    }

    private static bool PuertoValido(string? valor) =>
        string.IsNullOrWhiteSpace(valor) || (int.TryParse(valor, out var puerto) && puerto is > 0 and <= 65535);

    private static bool EsDireccionValida(string? direccion)
    {
        if (string.IsNullOrWhiteSpace(direccion))
            return false;
        try
        {
            _ = new MailAddress(direccion);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
