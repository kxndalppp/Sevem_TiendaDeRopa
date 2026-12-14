using Abstracciones;

namespace LogicaDeNegocio;

public sealed class AccesosPanel(IAccesosPanelDA datos)
{
    private static readonly Dictionary<string,string[]> Roles = new()
    {
        ["Administrador"] = ["Resumen","Clientes","Reportes","Resenas","Tarifas","Pedidos","Pagos","Envios",
            "Inventario","Venta","Codigos","Caja","Contenido","Promociones","Rentabilidad","Compras","Auditoria"],
        ["Vendedor"] = ["Venta","Codigos"],
        ["Inventario"] = ["Inventario","Codigos","Compras"],
        ["Envios"] = ["Envios"]
    };

    public static bool Permite(PerfilPanel? perfil, string? permiso)
    {
        if (perfil is null || permiso is null) return false;
        if (permiso == "SeguridadPersonal") return perfil.Perfil == "Propietario" || Roles.ContainsKey(perfil.Perfil);
        if (permiso == "Accesos") return perfil.Perfil == "Propietario";
        if (!Roles["Administrador"].Contains(permiso)) return false;
        if (perfil.Perfil == "Propietario") return true;
        return Roles.TryGetValue(perfil.Perfil, out var baseRol)
            && !perfil.Denegados.Split(',').Contains(permiso)
            && (baseRol.Contains(permiso) || perfil.Concedidos.Split(',').Contains(permiso));
    }

    public Task<PerfilPanel?> BuscarAsync(int id) => datos.BuscarAsync(id);
    public Task<IEnumerable<PerfilPanel>> ListarAsync() => datos.ListarAsync();

    public Task<bool> ActualizarAsync(int propietario, int usuarioId, string perfil, string[] concedidos, string[] denegados)
    {
        if (usuarioId < 1 || propietario == usuarioId || string.IsNullOrWhiteSpace(perfil) || !Roles.ContainsKey(perfil)
            || concedidos.Concat(denegados).Except(Roles["Administrador"]).Any()
            || concedidos.Intersect(denegados).Any())
            throw new ArgumentException("Revisá la cuenta, el perfil y los permisos seleccionados.");
        return datos.ActualizarAsync(propietario,new(usuarioId,perfil,string.Join(',',concedidos.Distinct()),
            string.Join(',',denegados.Distinct())));
    }
}
