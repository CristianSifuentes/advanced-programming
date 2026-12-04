using AutoShop.Store;
using AutoShop.Store.Colecciones;

namespace AutoShop.Tests;

// Lección 25: colas FIFO.
public class ColasTests
{
    private static Coche NuevoCoche(string marca) => new(marca, "X", 180m, 4, 100m, "Gasolina", "Delantera");

    [Fact]
    public void ColaTaller_AtiendeEnOrdenDeLlegada()
    {
        ColaTaller taller = new(5);
        Coche a = NuevoCoche("A"), b = NuevoCoche("B"), c = NuevoCoche("C");
        taller.Llegar(a);
        taller.Llegar(b);
        taller.Llegar(c);

        List<VehiculoMotorizado> orden = [];
        while (taller.TryAtenderSiguiente(out VehiculoMotorizado? v))
        {
            orden.Add(v);
        }

        Assert.Equal([a, b, c], orden);
    }

    [Fact]
    public void ColaTaller_RechazaDuplicadosYExcesoDeCapacidad()
    {
        ColaTaller taller = new(1);
        Coche a = NuevoCoche("A");

        Assert.Equal(1, taller.Llegar(a).Valor);
        Assert.False(taller.Llegar(a).Exito);
        Assert.False(taller.Llegar(NuevoCoche("B")).Exito);
        Assert.Equal(1, taller.EnEspera);
    }

    [Fact]
    public void ColaTaller_VerSiguienteNoSaca()
    {
        ColaTaller taller = new(2);
        taller.Llegar(NuevoCoche("A"));

        Assert.True(taller.TryVerSiguiente(out _));
        Assert.Equal(1, taller.EnEspera);
    }

    [Fact]
    public void ColaCircular_DaLaVueltaYCreceSinPerderElOrden()
    {
        ColaCircular<int> cola = new(capacidadInicial: 2);
        cola.Enqueue(1);
        cola.Enqueue(2);
        Assert.Equal(1, cola.Dequeue());
        cola.Enqueue(3);          // da la vuelta: casilla 0
        cola.Enqueue(4);          // lleno → crece

        Assert.Equal(4, cola.Capacidad);
        Assert.Equal([2, 3, 4], cola);
        Assert.Equal(2, cola.Dequeue());
    }

    [Fact]
    public void ColaCircular_Vacia_DequeueLanzaYTryDequeueNo()
    {
        ColaCircular<string> cola = new();
        Assert.Throws<InvalidOperationException>(() => cola.Dequeue());
        Assert.False(cola.TryDequeue(out _));
        Assert.False(cola.TryPeek(out _));
    }

    [Fact]
    public void ColaCircular_ModificarDuranteElRecorrido_Lanza()
    {
        ColaCircular<int> cola = new();
        cola.Enqueue(1);
        cola.Enqueue(2);

        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (int _ in cola)
            {
                cola.Enqueue(9);
            }
        });
    }
}
