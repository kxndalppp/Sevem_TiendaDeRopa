using System.Text.Json;
using Web.Models;

namespace Web.Services;

public sealed class ServicioCheckout(ISession sesion)
{
    private const string IntentoKey = "Checkout.Intento";
    private const string ConfirmadoKey = "Checkout.Confirmado";

    private static string FirmaCarrito(CarritoViewModel carrito, int? usuarioId) =>
        JsonSerializer.Serialize(new
        {
            usuarioId,
            items = carrito.Items.OrderBy(i => i.VarianteId).Select(i => new { i.VarianteId, i.Cantidad, i.Precio })
        });

    public Guid Iniciar(CarritoViewModel carrito, int? usuarioId)
    {
        var firma = FirmaCarrito(carrito, usuarioId);
        if (!Guid.TryParse(sesion.GetString(IntentoKey), out var intento)
            || sesion.GetString("Checkout.Firma") != firma)
        {
            intento = Guid.NewGuid();
            sesion.SetString(IntentoKey, intento.ToString());
            sesion.SetString("Checkout.Firma", firma);
        }
        return intento;
    }

    public bool Reconoce(Guid id) => id != Guid.Empty &&
        (sesion.GetString(IntentoKey) == id.ToString() || sesion.GetString(ConfirmadoKey) == id.ToString());

    public bool Vigente(Guid id, CarritoViewModel carrito, int? usuarioId) =>
        carrito.Items.Count > 0 && sesion.GetString(IntentoKey) == id.ToString() &&
        sesion.GetString("Checkout.Firma") == FirmaCarrito(carrito, usuarioId);

    public void Invalidar()
    {
        sesion.Remove(IntentoKey);
        sesion.Remove("Checkout.Firma");
    }

    public void Finalizar(Guid id)
    {
        if (sesion.GetString(IntentoKey) != id.ToString()) return;
        sesion.SetString(ConfirmadoKey, id.ToString());
        Invalidar();
        sesion.Remove(ServicioCarrito.CarritoKey);
    }
}
