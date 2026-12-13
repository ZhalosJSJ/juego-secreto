using System.Text.Json;
using Escritorio;
using Xunit;

namespace Escritorio.Pruebas;

public class HorarioPruebas
{
    // 2026-12-14 es lunes.
    static DateTime Lunes(int hora, int minuto = 0) => new(2026, 12, 14, hora, minuto, 0);

    [Theory]
    [InlineData("lun-vie", new[] { 1, 2, 3, 4, 5 })]
    [InlineData("sab,dom", new[] { 0, 6 })]
    [InlineData("Sábado, domingo", new[] { 0, 6 })]
    [InlineData("vie-lun", new[] { 0, 1, 5, 6 })]
    [InlineData("miércoles", new[] { 3 })]
    [InlineData("todos", new[] { 0, 1, 2, 3, 4, 5, 6 })]
    [InlineData("", new[] { 0, 1, 2, 3, 4, 5, 6 })]
    public void SeEntiendenLosDias(string texto, int[] esperados)
    {
        Assert.True(Horario.TryDias(texto, out var dias, out _));
        Assert.Equal(esperados, Enumerable.Range(0, 7).Where(d => dias[d]));
    }

    [Theory]
    [InlineData("lunes-x")]
    [InlineData("lu")]
    [InlineData("lun-mar-mie")]
    public void LosDiasMalEscritosDanError(string texto)
    {
        Assert.False(Horario.TryDias(texto, out _, out var error));
        Assert.NotEmpty(error);
    }

    [Theory]
    [InlineData("9:00", 9, 0)]
    [InlineData("09:30", 9, 30)]
    [InlineData("18", 18, 0)]
    [InlineData("24:00", 24, 0)]
    public void SeEntiendenLasHoras(string texto, int h, int m)
    {
        Assert.True(Horario.TryHora(texto, out var hora));
        Assert.Equal(TimeSpan.FromHours(h) + TimeSpan.FromMinutes(m), hora);
    }

    [Theory]
    [InlineData("25:00")]
    [InlineData("9:5")]
    [InlineData("9:60")]
    [InlineData("nueve")]
    [InlineData("")]
    [InlineData("-1:00")]
    public void LasHorasMalEscritasNoValen(string texto) => Assert.False(Horario.TryHora(texto, out _));

    [Fact]
    public void UnaFranjaDeDiaCorreSoloEnSuHorario()
    {
        var franja = new Franja { Dias = "lun-vie", Desde = "09:00", Hasta = "18:00" };
        Assert.Null(Horario.InicioSiCorre(franja, Lunes(8, 59)));
        Assert.Equal(Lunes(9), Horario.InicioSiCorre(franja, Lunes(9)));
        Assert.Equal(Lunes(9), Horario.InicioSiCorre(franja, Lunes(17, 59)));
        Assert.Null(Horario.InicioSiCorre(franja, Lunes(18)));
        Assert.Null(Horario.InicioSiCorre(franja, Lunes(10).AddDays(-1)));  // domingo
    }

    [Fact]
    public void UnaFranjaQueCruzaLaMedianochePerteneceAlDiaEnQueEmpieza()
    {
        var franja = new Franja { Dias = "vie", Desde = "22:00", Hasta = "02:00" };
        var viernes = Lunes(0).AddDays(4);
        Assert.Equal(viernes.AddHours(22), Horario.InicioSiCorre(franja, viernes.AddHours(23)));
        Assert.Equal(viernes.AddHours(22), Horario.InicioSiCorre(franja, viernes.AddDays(1).AddHours(1)));  // sábado 1:00
        Assert.Null(Horario.InicioSiCorre(franja, viernes.AddHours(1)));  // viernes 1:00: era del jueves, que no está
        Assert.Null(Horario.InicioSiCorre(franja, viernes.AddDays(1).AddHours(2)));
    }

    [Fact]
    public void MandaLaPrimeraFranjaEnElOrdenDeLosEscritorios()
    {
        var escritorios = new Dictionary<string, Escritorio>
        {
            ["trabajo"] = new() { Horario = [new() { Dias = "lun-vie", Desde = "09:00", Hasta = "18:00" }] },
            ["juegos"] = new() { Horario = [new() { Dias = "todos", Desde = "17:00", Hasta = "23:00" }] },
        };
        Assert.Equal(new FranjaActiva("trabajo", Lunes(9)), Horario.Activa(escritorios, Lunes(17, 30)));
        Assert.Equal(new FranjaActiva("juegos", Lunes(17)), Horario.Activa(escritorios, Lunes(18)));
        Assert.Null(Horario.Activa(escritorios, Lunes(23, 30)));
    }

    static Dictionary<string, Escritorio> Escritorios(string? alTerminar) => new()
    {
        ["general"] = new(),
        ["trabajo"] = new() { AlTerminar = alTerminar },
        ["juegos"] = new(),
    };

    [Fact]
    public void AlEmpezarUnaFranjaSeCambiaASuEscritorio()
    {
        var seguidor = new SeguidorDeHorario();
        var escritorios = Escritorios(null);
        Assert.Equal(new CambioDeHorario("trabajo"), seguidor.Revisar(new("trabajo", Lunes(9)), "general", escritorios));
        // Mientras sigue la misma franja, nada (aunque el usuario se haya ido a otro).
        Assert.Null(seguidor.Revisar(new("trabajo", Lunes(9)), "juegos", escritorios));
        // Si ya estaba en ese escritorio, no hace falta cambiar.
        Assert.Null(new SeguidorDeHorario().Revisar(new("trabajo", Lunes(9)), "trabajo", escritorios));
    }

    [Fact]
    public void AlTerminarSinIndicacionSeQuedaDondeEsta()
    {
        var seguidor = new SeguidorDeHorario();
        var escritorios = Escritorios(null);
        seguidor.Revisar(new("trabajo", Lunes(9)), "general", escritorios);
        Assert.Null(seguidor.Revisar(null, "trabajo", escritorios));
    }

    [Theory]
    [InlineData("anterior", "general")]
    [InlineData("libre", null)]
    [InlineData("juegos", "juegos")]
    [InlineData("JUEGOS", "juegos")]
    public void AlTerminarVaADondeDiga(string alTerminar, string? destino)
    {
        var seguidor = new SeguidorDeHorario();
        var escritorios = Escritorios(alTerminar);
        seguidor.Revisar(new("trabajo", Lunes(9)), "general", escritorios);
        Assert.Equal(new CambioDeHorario(destino), seguidor.Revisar(null, "trabajo", escritorios));
    }

    [Fact]
    public void AlTerminarSeRespetaElCambioHechoAMano()
    {
        var seguidor = new SeguidorDeHorario();
        var escritorios = Escritorios("anterior");
        seguidor.Revisar(new("trabajo", Lunes(9)), "general", escritorios);
        Assert.Null(seguidor.Revisar(null, "juegos", escritorios));
    }

    [Fact]
    public void FranjasSeguidasRecuerdanDondeEstabaAlPrincipio()
    {
        var seguidor = new SeguidorDeHorario();
        var escritorios = new Dictionary<string, Escritorio>
        {
            ["general"] = new(),
            ["trabajo"] = new(),
            ["juegos"] = new() { AlTerminar = "anterior" },
        };
        seguidor.Revisar(new("trabajo", Lunes(9)), "general", escritorios);
        Assert.Equal(new CambioDeHorario("juegos"), seguidor.Revisar(new("juegos", Lunes(18)), "trabajo", escritorios));
        Assert.Equal(new CambioDeHorario("general"), seguidor.Revisar(null, "juegos", escritorios));
    }

    [Fact]
    public void ElMismoEscritorioOtroDiaEsUnaFranjaNueva()
    {
        var seguidor = new SeguidorDeHorario();
        var escritorios = Escritorios(null);
        seguidor.Revisar(new("trabajo", Lunes(9)), "general", escritorios);
        seguidor.Revisar(null, "juegos", escritorios);
        Assert.Equal(new CambioDeHorario("trabajo"), seguidor.Revisar(new("trabajo", Lunes(9).AddDays(1)), "juegos", escritorios));
    }

    [Fact]
    public void ReiniciarNoCambiaNadaHastaLaProximaFranja()
    {
        var seguidor = new SeguidorDeHorario();
        var escritorios = Escritorios(null);
        seguidor.Reiniciar(new("trabajo", Lunes(9)), "juegos");
        Assert.Null(seguidor.Revisar(new("trabajo", Lunes(9)), "juegos", escritorios));
    }

    [Fact]
    public void ElHorarioSeLeeYSeEscribeEnElJson()
    {
        const string texto = """{ "escritorios": { "trabajo": { "horario": [ { "dias": "lun-vie", "desde": "8:30", "hasta": "17:00" } ], "alTerminar": "anterior", "tema": "claro", "acento": "#ABC" } } }""";
        var config = JsonSerializer.Deserialize<Config>(texto, Json.Opciones)!;
        var trabajo = config.Escritorios["trabajo"];
        Assert.Equal("8:30", trabajo.Horario![0].Desde);
        Assert.Equal("anterior", trabajo.AlTerminar);
        Assert.Equal("claro", config.TemaDe(trabajo));
        Assert.Equal("#aabbcc", config.AcentoDe(trabajo));
        Assert.Null(Horario.Validar(trabajo.Horario[0]));
        Assert.NotNull(Horario.Validar(new Franja { Desde = "8.30" }));
    }

    [Fact]
    public void SinTemaPropioElEscritorioUsaElGeneral()
    {
        var config = new Config { Tema = "auto", Acento = "#112233" };
        Assert.Equal("auto", config.TemaDe(new Escritorio()));
        Assert.Equal("#112233", config.AcentoDe(new Escritorio { Acento = "rojo" }));  // un acento inválido no cuenta
        Assert.Null(new Config().AcentoDe(null));
    }

    [Fact]
    public void LaMigracionAgregaLosEscritoriosDeFabricaSinTocarLoDelUsuario()
    {
        const string texto = """
        { "formato": 4,
          "widgets": { "reloj": { "integrado": "reloj" } },
          "escritorios": {
            "trabajo": { "titulo": "Trabajo" },
            "widgets": { "titulo": "Solo widgets" } } }
        """;
        var config = JsonSerializer.Deserialize<Config>(texto, Json.Opciones)!;
        Assert.True(config.Completar());
        Assert.Equal(["trabajo", "widgets", "juegos"], config.Escritorios.Keys);
        Assert.Equal("General", config.Escritorios["widgets"].Titulo);   // conserva su id
        Assert.NotNull(config.Escritorios["trabajo"].Acento);
        Assert.Equal(["reloj", "rendimiento", "reproductor", "baterias"], config.Escritorios["juegos"].Widgets!.Keys);

        // Uno que el usuario cambió no se toca.
        var propia = JsonSerializer.Deserialize<Config>("""{ "formato": 4, "escritorios": { "widgets": { "titulo": "Mío" }, "trabajo": { "titulo": "Oficina" } } }""", Json.Opciones)!;
        propia.Completar();
        Assert.Equal("Mío", propia.Escritorios["widgets"].Titulo);
        Assert.Null(propia.Escritorios["trabajo"].Acento);
        Assert.Contains("general", propia.Escritorios.Keys);
    }
}
