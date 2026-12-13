using System.Globalization;

namespace Escritorio;

/// <summary>Cómo se ve un widget: efecto de la ventana, opacidad del fondo y tamaño del contenido. Lógica pura.</summary>
public static class Apariencia
{
    public static readonly string[] Efectos = ["ninguno", "acrilico", "desenfoque"];

    /// <summary>Los diseños de cada widget incluido («opciones»: diseno). El primero es el de siempre.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Disenos = new Dictionary<string, string[]>
    {
        ["reproductor"] = ["tarjeta", "vinilo", "minimo", "portada", "neon", "casete", "cristal", "columna", "terminal", "ondas"],
        ["reloj"] = ["clasico", "digital", "analogico", "texto"],
        ["baterias"] = ["lista", "anillos", "compacto"],
        ["rendimiento"] = ["barras", "anillos", "grafica", "compacto"],
        ["notas"] = ["simple", "adhesiva", "cuaderno"],
        ["carpeta"] = ["cuadricula", "lista", "dock"],
    };

    /// <summary>El diseño pedido si existe para ese widget; si no, el primero (o null si el widget no tiene diseños).</summary>
    public static string? Diseno(string? integrado, string? pedido)
    {
        if (integrado is null || !Disenos.TryGetValue(integrado, out var lista))
            return null;
        return lista.FirstOrDefault(d => d.Equals(pedido?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? lista[0];
    }

    /// <summary>Un color «#rrggbb» (o «#rgb»), normalizado en minúsculas; null si no es un color.</summary>
    public static string? Acento(string? color)
    {
        var limpio = (color ?? "").Trim().ToLowerInvariant();
        if (limpio.Length == 4 && limpio[0] == '#')
            limpio = $"#{limpio[1]}{limpio[1]}{limpio[2]}{limpio[2]}{limpio[3]}{limpio[3]}";
        return limpio.Length == 7 && limpio[0] == '#' && limpio[1..].All(Uri.IsHexDigit) ? limpio : null;
    }

    public const double OpacidadMinima = 0.2;
    public const int ZoomMinimo = 50;
    public const int ZoomMaximo = 200;

    /// <summary>Con un efecto, el color del widget deja pasar parte de lo que hay detrás aunque la opacidad sea 100 %.</summary>
    const double TinteConEfecto = 0.6;

    public static string Efecto(string? efecto)
    {
        var limpio = (efecto ?? "").Trim().ToLowerInvariant().Replace("í", "i");
        return Efectos.Contains(limpio) ? limpio : "ninguno";
    }

    public static double Opacidad(double opacidad) =>
        double.IsFinite(opacidad) ? Math.Clamp(opacidad, OpacidadMinima, 1) : 1;

    public static int Zoom(int zoom) => zoom <= 0 ? 100 : Math.Clamp(zoom, ZoomMinimo, ZoomMaximo);

    /// <summary>
    /// Cuánto tapa el color de fondo de la página (0 a 1). Menos de 1 deja ver lo que hay detrás:
    /// el escritorio desenfocado (con efecto) o tal cual (sin efecto y con opacidad baja).
    /// </summary>
    public static double FondoDePagina(string? efecto, double opacidad)
    {
        var o = Opacidad(opacidad);
        return Math.Round(Efecto(efecto) == "ninguno" ? o : o * TinteConEfecto, 3);
    }

    /// <summary>Si la ventana tiene que ser traslúcida (y la página, pintar su fondo con transparencia).</summary>
    public static bool Traslucida(string? efecto, double opacidad) => FondoDePagina(efecto, opacidad) < 1;

    /// <summary>Lo que va en la dirección de la página: ?efecto=acrilico&amp;opacidad=0.85.</summary>
    public static string Numero(double valor) => valor.ToString("0.###", CultureInfo.InvariantCulture);
}
