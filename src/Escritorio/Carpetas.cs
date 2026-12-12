using System.Text.Json.Serialization;

namespace Escritorio;

/// <summary>Un programa que el usuario dejó en una carpeta de aplicaciones.</summary>
public sealed class AppCarpeta
{
    /// <summary>Nombre del proceso sin «.exe» (la clave con la que se reconoce abierto).</summary>
    [JsonPropertyName("programa")] public string Programa { get; set; } = "";
    [JsonPropertyName("nombre")] public string Nombre { get; set; } = "";
    /// <summary>Dónde está el .exe, para abrirlo cuando no está abierto.</summary>
    [JsonPropertyName("ruta")] public string Ruta { get; set; } = "";
    /// <summary>Id de la app de la Tienda (AUMID, «Familia!App»); vacío si es un programa normal.</summary>
    [JsonPropertyName("aumid")] public string Aumid { get; set; } = "";
}

/// <summary>Lo que el usuario eligió en un widget «carpeta» (se guarda en estado.json, clave: id del widget).</summary>
public sealed class CarpetaEstado
{
    /// <summary>true: muestra todo lo que esté abierto; false: solo las aplicaciones elegidas.</summary>
    [JsonPropertyName("todas")] public bool Todas { get; set; } = true;
    [JsonPropertyName("apps")] public List<AppCarpeta> Apps { get; set; } = new();
}

/// <summary>Una aplicación con ventanas abiertas ahora mismo.</summary>
public sealed record AppAbierta(string Programa, string Nombre, string Ruta, int Ventanas, bool Activa, string Aumid = "");

/// <summary>Lo que se pinta en la carpeta.</summary>
public sealed record ItemCarpeta(string Programa, string Nombre, string Ruta, bool Abierta, int Ventanas, bool Activa, bool Fijada);

/// <summary>Qué aplicaciones muestra una carpeta, según lo abierto y lo elegido (lógica pura, con pruebas).</summary>
public static class Carpetas
{
    /// <summary>«Brave.exe» y «brave» son el mismo programa.</summary>
    public static string Clave(string? programa) => Reglas.NormalizarPrograma(programa).ToLowerInvariant();

    /// <summary>
    /// Lo que se ve («Items») y lo que se puede agregar («Disponibles»: abiertas y todavía no elegidas;
    /// vacío si la carpeta muestra todo lo abierto).
    /// </summary>
    public static (List<ItemCarpeta> Items, List<ItemCarpeta> Disponibles) Combinar(CarpetaEstado estado, IReadOnlyList<AppAbierta> abiertas)
    {
        var fijadas = estado.Apps.Select(a => Clave(a.Programa)).ToHashSet();
        ItemCarpeta Abierta(AppAbierta a) => new(a.Programa, a.Nombre, a.Ruta, true, a.Ventanas, a.Activa, fijadas.Contains(Clave(a.Programa)));
        int PorNombre(ItemCarpeta x, ItemCarpeta y) => string.Compare(x.Nombre, y.Nombre, StringComparison.CurrentCultureIgnoreCase);

        if (estado.Todas)
        {
            var todas = abiertas.Select(Abierta).ToList();
            todas.Sort(PorNombre);
            return (todas, new());
        }

        var porClave = abiertas.GroupBy(a => Clave(a.Programa)).ToDictionary(g => g.Key, g => g.First());
        var items = new List<ItemCarpeta>();
        foreach (var fija in estado.Apps)
        {
            items.Add(porClave.TryGetValue(Clave(fija.Programa), out var viva)
                ? Abierta(viva) with { Nombre = string.IsNullOrWhiteSpace(fija.Nombre) ? viva.Nombre : fija.Nombre }
                : new(fija.Programa, string.IsNullOrWhiteSpace(fija.Nombre) ? fija.Programa : fija.Nombre, fija.Ruta, false, 0, false, true));
        }
        var disponibles = abiertas.Where(a => !fijadas.Contains(Clave(a.Programa))).Select(Abierta).ToList();
        disponibles.Sort(PorNombre);
        return (items, disponibles);
    }

    /// <summary>Agrega una aplicación a la carpeta (si ya estaba, no hace nada). Devuelve si cambió algo.</summary>
    public static bool Fijar(CarpetaEstado estado, AppAbierta app)
    {
        if (Clave(app.Programa).Length == 0 || estado.Apps.Any(a => Clave(a.Programa) == Clave(app.Programa)))
            return false;
        estado.Apps.Add(new AppCarpeta { Programa = Reglas.NormalizarPrograma(app.Programa), Nombre = app.Nombre, Ruta = app.Ruta, Aumid = app.Aumid });
        return true;
    }

    /// <summary>
    /// Pone al día la ruta (y el AUMID) de las elegidas que están abiertas: los programas que se actualizan
    /// cambian de carpeta (Discord a «app-1.0.9273», las apps de la Tienda a otra versión). Devuelve si cambió algo.
    /// </summary>
    public static bool Refrescar(CarpetaEstado estado, IReadOnlyList<AppAbierta> abiertas)
    {
        bool cambio = false;
        foreach (var fija in estado.Apps)
        {
            var viva = abiertas.FirstOrDefault(a => Clave(a.Programa) == Clave(fija.Programa));
            if (viva is null || viva.Ruta.Length == 0)
                continue;
            if (!string.Equals(fija.Ruta, viva.Ruta, StringComparison.OrdinalIgnoreCase))
            {
                fija.Ruta = viva.Ruta;
                cambio = true;
            }
            if (viva.Aumid.Length > 0 && fija.Aumid != viva.Aumid)
            {
                fija.Aumid = viva.Aumid;
                cambio = true;
            }
        }
        return cambio;
    }

    /// <summary>
    /// Si la ruta está dentro de «WindowsApps», la familia del paquete («Claude_pzs8sxrjxfjjc», sin versión
    /// ni arquitectura) y la ruta del .exe dentro del paquete («app\claude.exe»); si no, null.
    /// </summary>
    public static (string Familia, string Relativa)? PaqueteDe(string? ruta)
    {
        var partes = (ruta ?? "").Split('\\', '/');
        int i = Array.FindIndex(partes, p => p.Equals("WindowsApps", StringComparison.OrdinalIgnoreCase));
        if (i < 0 || i + 2 >= partes.Length)
            return null;
        // Nombre completo: Nombre_Versión_Arquitectura_Recurso_IdDelEditor (el recurso puede ir vacío).
        var campos = partes[i + 1].Split('_');
        if (campos.Length < 5 || campos[0].Length == 0 || campos[^1].Length == 0)
            return null;
        return ($"{campos[0]}_{campos[^1]}", string.Join('\\', partes[(i + 2)..]));
    }

    /// <summary>
    /// Programas instalados con Squirrel (Discord, Slack…): «…\Discord\app-1.0.9272\Discord.exe» →
    /// carpeta raíz («…\Discord») y nombre del .exe. Null si la ruta no tiene esa forma.
    /// </summary>
    public static (string Raiz, string Archivo)? SquirrelDe(string? ruta)
    {
        var partes = (ruta ?? "").Split('\\', '/');
        if (partes.Length < 3 || !partes[^2].StartsWith("app-", StringComparison.OrdinalIgnoreCase))
            return null;
        return (string.Join('\\', partes[..^2]), partes[^1]);
    }

    /// <summary>De varias carpetas «app-x.y.z», la de versión más alta (null si ninguna tiene versión).</summary>
    public static string? VersionMasNueva(IEnumerable<string> carpetas) =>
        carpetas
            .Select(c => (Carpeta: c, Nombre: c.Split('\\', '/')[^1]))
            .Select(x => (x.Carpeta, Version: x.Nombre.StartsWith("app-", StringComparison.OrdinalIgnoreCase) && Version.TryParse(x.Nombre.AsSpan(4), out var v) ? v : null))
            .Where(x => x.Version is not null)
            .OrderByDescending(x => x.Version)
            .Select(x => x.Carpeta)
            .FirstOrDefault();

    /// <summary>La saca de la carpeta. Devuelve si estaba.</summary>
    public static bool Quitar(CarpetaEstado estado, string? programa) =>
        estado.Apps.RemoveAll(a => Clave(a.Programa) == Clave(programa)) > 0;
}
