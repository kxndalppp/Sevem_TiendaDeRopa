using System.Security.Cryptography;
using System.Text;
using Abstracciones;
using Microsoft.AspNetCore.DataProtection;
using OtpNet;

namespace LogicaDeNegocio;

public sealed class DobleFactor(IFactorPanelDA datos, IDataProtectionProvider proteccion)
{
    public const string VersionClaim = "rageshit:version-panel";

    private IDataProtector Protector(int id) => proteccion.CreateProtector("RAGESHIT.Panel.Totp.v1", id.ToString());
    private ITimeLimitedDataProtector Alta(int id, Guid? version) =>
        Protector(id).CreateProtector($"Alta:{version:N}").ToTimeLimitedDataProtector();

    public Task<FactorPanel?> EstadoAsync(int id) => datos.ObtenerAsync(id);

    public (string Clave, string Solicitud) Iniciar(int id, Guid? version)
    {
        var clave = Base32Encoding.ToString(RandomNumberGenerator.GetBytes(20));
        return (clave, Alta(id, version).Protect(clave,TimeSpan.FromMinutes(5)));
    }

    private static byte[] Huella(string codigo) =>
        SHA256.HashData(Encoding.ASCII.GetBytes(codigo.ToUpperInvariant()));

    private static long? Paso(string clave, string codigo)
    {
        if (codigo.Length != 6 || !codigo.All(char.IsAsciiDigit)) return null;
        var totp = new Totp(Base32Encoding.ToBytes(clave));
        return totp.VerifyTotp(codigo, out var paso, new VerificationWindow(previous: 1, future: 1)) ? paso : null;
    }

    public async Task<string[]?> ConfirmarAsync(int id, Guid? version, string solicitud, string codigo)
    {
        string clave;
        try { clave = Alta(id, version).Unprotect(solicitud); }
        catch (CryptographicException) { return null; }
        if (Paso(clave, codigo.Trim()) is not long paso) return null;
        var respaldo = Enumerable.Range(0, 10).Select(_ => Convert.ToHexString(RandomNumberGenerator.GetBytes(16))).ToArray();
        return await datos.ActivarAsync(id,version,Protector(id).Protect(clave),paso,respaldo.Select(Huella).ToArray())
            ? respaldo : null;
    }

    public async Task<bool> VerificarAsync(int id, FactorPanel estado, string? codigo, bool desactivar = false)
    {
        if (estado.SecretoProtegido is null || estado.VersionAcceso is not Guid version ||
            string.IsNullOrWhiteSpace(codigo)) return false;
        codigo = codigo.Trim();
        if (codigo.Length == 32 && codigo.All(char.IsAsciiHexDigit))
            return await datos.ConsumirAsync(id,version,null,Huella(codigo),desactivar);
        string clave;
        try { clave = Protector(id).Unprotect(estado.SecretoProtegido); }
        catch (CryptographicException) { return false; }
        return Paso(clave,codigo) is long paso && await datos.ConsumirAsync(id,version,paso,null,desactivar);
    }
}
