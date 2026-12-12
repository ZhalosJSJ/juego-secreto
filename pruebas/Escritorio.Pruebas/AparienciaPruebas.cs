using System.Text.Json;
using Escritorio;
using Xunit;

namespace Escritorio.Pruebas;

public class AparienciaPruebas
{
    [Theory]
    [InlineData("acrilico", "acrilico")]
    [InlineData("Acrílico", "acrilico")]
    [InlineData(" desenfoque ", "desenfoque")]
    [InlineData("mica", "ninguno")]
    [InlineData(null, "ninguno")]
    [InlineData("", "ninguno")]
    public void ElEfectoDesconocidoQuedaEnNinguno(string? pedido, string esperado) =>
        Assert.Equal(esperado, Apariencia.Efecto(pedido));

    [Theory]
    [InlineData(1.5, 1)]
    [InlineData(0.05, 0.2)]
    [InlineData(0.8, 0.8)]
    [InlineData(double.NaN, 1)]
    public void LaOpacidadSeLimita(double pedida, double esperada) =>
        Assert.Equal(esperada, Apariencia.Opacidad(pedida));

    [Theory]
    [InlineData(0, 100)]
    [InlineData(10, 50)]
    [InlineData(500, 200)]
    [InlineData(125, 125)]
    public void ElZoomSeLimita(int pedido, int esperado) =>
        Assert.Equal(esperado, Apariencia.Zoom(pedido));

    [Fact]
    public void SinEfectoNiTransparenciaLaVentanaEsOpaca()
    {
        Assert.Equal(1, Apariencia.FondoDePagina("ninguno", 1));
        Assert.False(Apariencia.Traslucida("ninguno", 1));
    }

    [Fact]
    public void ConEfectoElFondoDejaPasarLoDeAtrasAunqueLaOpacidadSeaCompleta()
    {
        Assert.Equal(0.6, Apariencia.FondoDePagina("acrilico", 1));
        Assert.True(Apariencia.Traslucida("acrilico", 1));
        Assert.Equal(0.3, Apariencia.FondoDePagina("desenfoque", 0.5));
    }

    [Fact]
    public void SinEfectoLaOpacidadBajaTambienEsTraslucida()
    {
        Assert.Equal(0.7, Apariencia.FondoDePagina("ninguno", 0.7));
        Assert.True(Apariencia.Traslucida("ninguno", 0.7));
    }

    [Theory]
    [InlineData("reloj", "Analogico", "analogico")]
    [InlineData("reloj", "no-existe", "clasico")]
    [InlineData("reloj", null, "clasico")]
    [InlineData("reproductor", "ondas", "ondas")]
    [InlineData("ajustes", "lo-que-sea", null)]
    [InlineData(null, "x", null)]
    public void ElDisenoDesconocidoQuedaEnElPrimero(string? integrado, string? pedido, string? esperado) =>
        Assert.Equal(esperado, Apariencia.Diseno(integrado, pedido));

    [Fact]
    public void CadaWidgetIncluidoConPaginaPropiaTieneDisenos()
    {
        foreach (var widget in Config.PorDefecto().Widgets.Values.Where(w => w.Integrado is not null))
            Assert.True(Apariencia.Disenos.ContainsKey(widget.Integrado!), $"Falta la lista de diseños de «{widget.Integrado}»");
        Assert.All(Apariencia.Disenos.Values, lista => Assert.Equal(lista.Length, lista.Distinct().Count()));
    }

    [Fact]
    public void ElNumeroVaConPuntoDecimal() => Assert.Equal("0.85", Apariencia.Numero(0.85));

    [Fact]
    public void UnaConfiguracionAnteriorTraeLosValoresPorDefecto()
    {
        var config = JsonSerializer.Deserialize<Config>("""{"widgets":{"reloj":{"integrado":"reloj"}}}""")!;
        Assert.Equal("ninguno", config.Efecto);
        Assert.Equal(1, config.Widgets["reloj"].Opacidad);
        Assert.Equal(100, config.Widgets["reloj"].Zoom);
    }
}
