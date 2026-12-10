using Escritorio;
using Xunit;

namespace Escritorio.Pruebas;

public class CarpetasPruebas
{
    static AppAbierta Abierta(string programa, string nombre, int ventanas = 1, bool activa = false) =>
        new(programa, nombre, $@"C:\Apps\{programa}.exe", ventanas, activa);

    static readonly AppAbierta[] Abiertas =
    [
        Abierta("chrome", "Google Chrome", 3),
        Abierta("Discord", "Discord", activa: true),
        Abierta("brave", "Brave"),
    ];

    [Fact]
    public void ModoTodasMuestraLoAbiertoPorNombre()
    {
        var (items, disponibles) = Carpetas.Combinar(new CarpetaEstado { Todas = true }, Abiertas);
        Assert.Equal(["Brave", "Discord", "Google Chrome"], items.Select(i => i.Nombre));
        Assert.All(items, i => Assert.True(i.Abierta));
        Assert.True(items.Single(i => i.Programa == "Discord").Activa);
        Assert.Equal(3, items.Single(i => i.Programa == "chrome").Ventanas);
        Assert.Empty(disponibles);
    }

    [Fact]
    public void ModoElegidasMantieneElOrdenYMarcaLasCerradas()
    {
        var estado = new CarpetaEstado
        {
            Todas = false,
            Apps =
            {
                new AppCarpeta { Programa = "Spotify", Nombre = "Spotify", Ruta = @"C:\Apps\Spotify.exe" },
                new AppCarpeta { Programa = "Brave.exe", Nombre = "Brave Browser", Ruta = @"C:\Apps\brave.exe" },
            },
        };
        var (items, disponibles) = Carpetas.Combinar(estado, Abiertas);
        Assert.Equal(["Spotify", "Brave Browser"], items.Select(i => i.Nombre));
        Assert.False(items[0].Abierta);
        Assert.Equal(@"C:\Apps\Spotify.exe", items[0].Ruta);
        Assert.True(items[1].Abierta);
        Assert.All(items, i => Assert.True(i.Fijada));
        // Lo que se puede agregar: lo abierto que no está elegido (sin importar mayúsculas ni «.exe»).
        Assert.Equal(["Discord", "Google Chrome"], disponibles.Select(i => i.Nombre));
    }

    [Fact]
    public void FijarYQuitarNoDuplican()
    {
        var estado = new CarpetaEstado { Todas = false };
        Assert.True(Carpetas.Fijar(estado, Abiertas[1]));
        Assert.False(Carpetas.Fijar(estado, Abierta("DISCORD.exe", "Discord")));
        Assert.False(Carpetas.Fijar(estado, Abierta("", "Nada")));
        Assert.Single(estado.Apps);
        Assert.Equal("Discord", estado.Apps[0].Programa);
        Assert.False(Carpetas.Quitar(estado, "otra"));
        Assert.True(Carpetas.Quitar(estado, "discord.exe"));
        Assert.Empty(estado.Apps);
    }

    [Fact]
    public void ElEstadoDeLasCarpetasVaYVuelve()
    {
        var estado = new Estado();
        estado.Carpetas["carpeta"] = new CarpetaEstado { Todas = false, Apps = { new AppCarpeta { Programa = "brave", Nombre = "Brave", Ruta = @"C:\x\brave.exe" } } };
        var copia = System.Text.Json.JsonSerializer.Deserialize<Estado>(System.Text.Json.JsonSerializer.Serialize(estado))!;
        Assert.False(copia.Carpetas["carpeta"].Todas);
        Assert.Equal("brave", copia.Carpetas["carpeta"].Apps.Single().Programa);
        Assert.True(System.Text.Json.JsonSerializer.Deserialize<Estado>("{}")!.Carpetas.Count == 0);
    }

    [Fact]
    public void LaCarpetaSePuedeAgregarVariasVeces()
    {
        var config = Config.PorDefecto();
        Assert.Contains(config.IncluidosParaAgregar(), i => i.Plantilla.Integrado == "carpeta");
        Assert.DoesNotContain(config.IncluidosQueFaltan(), i => i.Plantilla.Integrado == "carpeta");
        Assert.Equal("carpeta-2", config.IdLibre("carpeta"));
    }
}
