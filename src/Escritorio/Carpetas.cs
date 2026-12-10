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
}

/// <summary>Lo que el usuario eligió en un widget «carpeta» (se guarda en estado.json, clave: id del widget).</summary>
public sealed class CarpetaEstado
{
    /// <summary>true: muestra todo lo que esté abierto; false: solo las aplicaciones elegidas.</summary>
    [JsonPropertyName("todas")] public bool Todas { get; set; } = true;
    [JsonPropertyName("apps")] public List<AppCarpeta> Apps { get; set; } = new();
}

/// <summary>Una aplicación con ventanas abiertas ahora mismo.</summary>
public sealed record AppAbierta(string Programa, string Nombre, string Ruta, int Ventanas, bool Activa);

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
        estado.Apps.Add(new AppCarpeta { Programa = Reglas.NormalizarPrograma(app.Programa), Nombre = app.Nombre, Ruta = app.Ruta });
        return true;
    }

    /// <summary>La saca de la carpeta. Devuelve si estaba.</summary>
    public static bool Quitar(CarpetaEstado estado, string? programa) =>
        estado.Apps.RemoveAll(a => Clave(a.Programa) == Clave(programa)) > 0;
}
