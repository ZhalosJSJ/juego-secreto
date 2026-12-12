namespace Escritorio;

/// <summary>
/// Cuenta clics seguidos en el mismo lugar (el triple clic sobre el fondo del escritorio): cada clic
/// tiene que llegar a tiempo del anterior y cerca de él. Lógica pura, con pruebas.
/// </summary>
public sealed class ContadorDeClics(int clicsPedidos, uint intervaloMs, int distancia)
{
    int cuenta;
    uint ultimo;
    int x, y;

    /// <summary>Anota un clic (tiempo en ms, como el de Windows, que da la vuelta). True al completar la serie.</summary>
    public bool Registrar(uint tiempoMs, int px, int py)
    {
        bool seguido = cuenta > 0
            && unchecked(tiempoMs - ultimo) <= intervaloMs
            && Math.Abs(px - x) <= distancia
            && Math.Abs(py - y) <= distancia;
        cuenta = seguido ? cuenta + 1 : 1;
        ultimo = tiempoMs;
        x = px;
        y = py;
        if (cuenta < clicsPedidos)
            return false;
        cuenta = 0;
        return true;
    }

    /// <summary>Un clic en otro lado corta la serie.</summary>
    public void Reiniciar() => cuenta = 0;
}
