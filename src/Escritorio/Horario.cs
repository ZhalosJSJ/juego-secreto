using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;

namespace Escritorio;

/// <summary>Una franja del horario de un escritorio: «lun-vie», de 09:00 a 18:00. Si «hasta» es menor que «desde», cruza la medianoche.</summary>
public sealed class Franja
{
    /// <summary>«todos», «lun-vie», «sab,dom», «lun,mie,vie»… (también con los nombres completos).</summary>
    [JsonPropertyName("dias")] public string Dias { get; set; } = "lun-vie";
    [JsonPropertyName("desde")] public string Desde { get; set; } = "09:00";
    [JsonPropertyName("hasta")] public string Hasta { get; set; } = "18:00";
}

/// <summary>Una franja que está corriendo ahora: de qué escritorio es y cuándo empezó (para distinguir un día del otro).</summary>
public readonly record struct FranjaActiva(string Escritorio, DateTime Inicio);

/// <summary>Horario por escritorio: qué franja vale a cierta hora. Lógica pura.</summary>
public static class Horario
{
    // Índices de DayOfWeek: domingo = 0.
    static readonly string[] Abreviaturas = ["dom", "lun", "mar", "mie", "jue", "vie", "sab"];

    /// <summary>Los días de la semana que nombra el texto, indexados por <see cref="DayOfWeek"/>.</summary>
    public static bool TryDias(string? texto, out bool[] dias, out string error)
    {
        dias = new bool[7];
        error = "";
        var limpio = SinTildes((texto ?? "").Trim().ToLowerInvariant());
        if (limpio is "" or "todos" or "todo" or "diario" or "siempre")
        {
            Array.Fill(dias, true);
            return true;
        }
        foreach (var parte in limpio.Split([',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries))
        {
            var extremos = parte.Split('-');
            if (extremos.Length > 2 || !TryDia(extremos[0], out int desde) || !TryDia(extremos[^1], out int hasta))
            {
                error = $"no entiendo «{parte}» como día (use lun, mar, mie, jue, vie, sab, dom o un rango como lun-vie)";
                return false;
            }
            // Un rango puede dar la vuelta: «vie-lun» = viernes, sábado, domingo y lunes.
            for (int d = desde; ; d = (d + 1) % 7)
            {
                dias[d] = true;
                if (d == hasta)
                    break;
            }
        }
        return true;
    }

    static bool TryDia(string texto, out int dia)
    {
        // Las tres primeras letras bastan: «mie», «miercoles», «sábado»…
        dia = texto.Length >= 3 ? Array.IndexOf(Abreviaturas, texto[..3]) : -1;
        return dia >= 0;
    }

    /// <summary>«9:00», «09:30», «18» o «23:59». 24:00 vale como fin del día.</summary>
    public static bool TryHora(string? texto, out TimeSpan hora)
    {
        hora = default;
        var partes = (texto ?? "").Trim().Split(':');
        if (partes.Length is < 1 or > 2
            || !int.TryParse(partes[0], NumberStyles.None, CultureInfo.InvariantCulture, out int h)
            || (partes.Length == 2 && (partes[1].Length != 2 || !int.TryParse(partes[1], NumberStyles.None, CultureInfo.InvariantCulture, out _))))
            return false;
        int m = partes.Length == 2 ? int.Parse(partes[1], CultureInfo.InvariantCulture) : 0;
        if (h > 24 || m > 59 || (h == 24 && m > 0))
            return false;
        hora = new TimeSpan(h, m, 0);
        return true;
    }

    /// <summary>Por qué una franja no sirve, o null si está bien.</summary>
    public static string? Validar(Franja franja)
    {
        if (!TryDias(franja.Dias, out _, out var error))
            return error;
        if (!TryHora(franja.Desde, out _))
            return $"«{franja.Desde}» no es una hora (use 09:00)";
        if (!TryHora(franja.Hasta, out _))
            return $"«{franja.Hasta}» no es una hora (use 18:00)";
        return null;
    }

    /// <summary>
    /// Si la franja corre en este momento, cuándo empezó. Una franja que cruza la medianoche pertenece al día
    /// en que empieza; desde = hasta es el día entero.
    /// </summary>
    public static DateTime? InicioSiCorre(Franja franja, DateTime ahora)
    {
        if (!TryDias(franja.Dias, out var dias, out _) || !TryHora(franja.Desde, out var desde) || !TryHora(franja.Hasta, out var hasta))
            return null;
        var hoy = ahora.Date;
        var ayer = hoy.AddDays(-1);
        var hora = ahora.TimeOfDay;
        if (desde < hasta)
            return dias[(int)hoy.DayOfWeek] && hora >= desde && hora < hasta ? hoy + desde : null;
        // Cruza la medianoche (o dura 24 h).
        if (dias[(int)hoy.DayOfWeek] && hora >= desde)
            return hoy + desde;
        if (dias[(int)ayer.DayOfWeek] && hora < hasta)
            return ayer + desde;
        return null;
    }

    /// <summary>La franja que vale ahora: la primera que corre, en el orden de los escritorios. Si ninguna, null.</summary>
    public static FranjaActiva? Activa(IEnumerable<KeyValuePair<string, Escritorio>> escritorios, DateTime ahora)
    {
        foreach (var (id, escritorio) in escritorios)
            foreach (var franja in escritorio.Horario ?? [])
                if (InicioSiCorre(franja, ahora) is { } inicio)
                    return new FranjaActiva(id, inicio);
        return null;
    }

    public static bool HayHorarios(IEnumerable<Escritorio> escritorios) =>
        escritorios.Any(e => e.Horario is { Count: > 0 });

    static string SinTildes(string texto)
    {
        var sb = new StringBuilder(texto.Length);
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}

/// <summary>Qué hacer al revisar el horario: cambiar al escritorio <see cref="Destino"/> (null = libre).</summary>
public readonly record struct CambioDeHorario(string? Destino);

/// <summary>
/// Sigue el horario entre una revisión y la siguiente y decide los cambios:
/// al empezar una franja se cambia a su escritorio (aunque el usuario esté en otro); al terminar, si el
/// escritorio dice «alTerminar» y el usuario no se movió, se va a donde diga («anterior», «libre» o un id).
/// Un cambio a mano se respeta hasta la próxima franja.
/// </summary>
public sealed class SeguidorDeHorario
{
    FranjaActiva? vista;
    string? antes;  // dónde estaba el usuario cuando empezó la cadena de franjas

    /// <summary>Lo último que se vio (para no volver a aplicar lo mismo).</summary>
    public FranjaActiva? Vista => vista;

    /// <summary>Toma lo que vale ahora como ya visto, sin cambiar nada (al reanudar el horario o al arrancar con --escritorio).</summary>
    public void Reiniciar(FranjaActiva? ahora, string? actual)
    {
        vista = ahora;
        antes = actual;
    }

    public CambioDeHorario? Revisar(FranjaActiva? ahora, string? actual, IReadOnlyDictionary<string, Escritorio> escritorios)
    {
        if (ahora == vista)
            return null;
        var anterior = vista;
        vista = ahora;

        if (ahora is { } nueva)
        {
            if (anterior is null)
                antes = actual;  // empieza una cadena: se recuerda dónde estaba
            return actual == nueva.Escritorio ? null : new CambioDeHorario(nueva.Escritorio);
        }

        // Terminó una franja y no empezó otra.
        var volverA = antes;
        antes = null;
        var termino = anterior!.Value.Escritorio;
        if (actual != termino || !escritorios.TryGetValue(termino, out var escritorio))
            return null;  // el usuario se fue a otro escritorio: se respeta
        var alTerminar = escritorio.AlTerminar?.Trim();
        if (string.IsNullOrEmpty(alTerminar))
            return null;
        string? destino = alTerminar.ToLowerInvariant() switch
        {
            "anterior" => volverA is not null && escritorios.ContainsKey(volverA) ? volverA : null,
            "libre" => null,
            _ => escritorios.Keys.FirstOrDefault(k => k.Equals(alTerminar, StringComparison.OrdinalIgnoreCase)) ?? termino,
        };
        return destino == actual ? null : new CambioDeHorario(destino);
    }
}
