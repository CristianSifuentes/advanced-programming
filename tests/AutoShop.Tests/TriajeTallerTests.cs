using AutoShop.Store;

namespace AutoShop.Tests;

// Lección 29: PriorityQueue con desempate por turno.
public class TriajeTallerTests
{
    private static List<VehiculoMotorizado> AtenderTodos(TriajeTaller triaje)
    {
        List<VehiculoMotorizado> orden = [];
        while (triaje.TryAtender(out VehiculoMotorizado? v, out _))
        {
            orden.Add(v);
        }
        return orden;
    }

    [Fact]
    public void Atiende_PrimeroLoMasUrgente()
    {
        TriajeTaller triaje = new();
        Coche baja = new(), critica = new(), normal = new();
        triaje.Registrar(baja, Urgencia.Baja);
        triaje.Registrar(critica, Urgencia.Critica);
        triaje.Registrar(normal, Urgencia.Normal);

        Assert.Equal([critica, normal, baja], AtenderTodos(triaje));
    }

    [Fact]
    public void ConLaMismaUrgencia_RespetaElOrdenDeLlegada()
    {
        TriajeTaller triaje = new();
        List<Coche> coches = [.. Enumerable.Range(0, 20).Select(_ => new Coche())];
        foreach (Coche c in coches)
        {
            triaje.Registrar(c, Urgencia.Alta);
        }

        Assert.Equal(coches, AtenderTodos(triaje));
    }

    [Fact]
    public void Reclasificar_CambiaLaUrgenciaYConservaElTurno()
    {
        TriajeTaller triaje = new();
        Coche primero = new(), segundo = new();
        triaje.Registrar(primero, Urgencia.Baja);
        triaje.Registrar(segundo, Urgencia.Critica);

        Assert.True(triaje.Reclasificar(primero, Urgencia.Critica));

        Assert.Equal([primero, segundo], AtenderTodos(triaje));
    }

    [Fact]
    public void Reclasificar_UnoQueNoEsta_DevuelveFalse() =>
        Assert.False(new TriajeTaller().Reclasificar(new Coche(), Urgencia.Alta));

    [Fact]
    public void UrgenciaDesconocida_Lanza() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new TriajeTaller().Registrar(new Coche(), (Urgencia)99));

    [Fact]
    public void VerSiguiente_NoSaca()
    {
        TriajeTaller triaje = new();
        triaje.Registrar(new Coche(), Urgencia.Normal);

        Assert.True(triaje.TryVerSiguiente(out _));
        Assert.Equal(1, triaje.Pendientes);
    }
}
