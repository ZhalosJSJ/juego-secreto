using Escritorio;
using Xunit;

namespace Escritorio.Pruebas;

public class ClicsPruebas
{
    static ContadorDeClics Nuevo() => new(3, 500, 4);

    [Fact]
    public void TresClicsSeguidosEnElMismoLugarCompletanLaSerie()
    {
        var contador = Nuevo();
        Assert.False(contador.Registrar(1000, 100, 100));
        Assert.False(contador.Registrar(1300, 101, 99));
        Assert.True(contador.Registrar(1600, 102, 100));
    }

    [Fact]
    public void ElCuartoClicEmpiezaOtraSerie()
    {
        var contador = Nuevo();
        contador.Registrar(0, 0, 0);
        contador.Registrar(100, 0, 0);
        Assert.True(contador.Registrar(200, 0, 0));
        Assert.False(contador.Registrar(300, 0, 0));
        Assert.False(contador.Registrar(400, 0, 0));
        Assert.True(contador.Registrar(500, 0, 0));
    }

    [Fact]
    public void UnClicTardioReiniciaLaCuenta()
    {
        var contador = Nuevo();
        contador.Registrar(0, 0, 0);
        contador.Registrar(400, 0, 0);
        Assert.False(contador.Registrar(1000, 0, 0));  // 600 ms: empieza otra serie
        Assert.False(contador.Registrar(1200, 0, 0));
        Assert.True(contador.Registrar(1400, 0, 0));
    }

    [Fact]
    public void UnClicLejosReiniciaLaCuenta()
    {
        var contador = Nuevo();
        contador.Registrar(0, 0, 0);
        contador.Registrar(100, 0, 0);
        Assert.False(contador.Registrar(200, 50, 0));
    }

    [Fact]
    public void ReiniciarCortaLaSerie()
    {
        var contador = Nuevo();
        contador.Registrar(0, 0, 0);
        contador.Registrar(100, 0, 0);
        contador.Reiniciar();
        Assert.False(contador.Registrar(200, 0, 0));
    }

    [Fact]
    public void ElRelojDeWindowsPuedeDarLaVuelta()
    {
        var contador = Nuevo();
        contador.Registrar(uint.MaxValue - 100, 0, 0);
        contador.Registrar(uint.MaxValue - 1, 0, 0);
        Assert.True(contador.Registrar(150, 0, 0));
    }
}
