using AutoShop.Store;

namespace AutoShop.Tests;

// Lección 23: un tipo por valor se COPIA; uno por referencia se COMPARTE.
public class NeumaticoTests
{
    [Fact]
    public void Asignar_UnStruct_CopiaLosDatos()
    {
        Neumatico original = new(1.8m, 40);
        Neumatico copia = original;

        copia = copia.Inflado();

        Assert.Equal(1.8m, original.PresionBar);
        Assert.Equal(Neumatico.PresionRecomendada, copia.PresionBar);
    }

    [Fact]
    public void Igualdad_EsPorValor()
    {
        Assert.Equal(new Neumatico(2.3m, 0), Neumatico.Nuevo);
        Assert.True(new Neumatico(2.3m, 0) == Neumatico.Nuevo);
    }

    [Theory]
    [InlineData(79, false)]
    [InlineData(80, true)]
    public void NecesitaCambio_DesdeEl80PorCiento(int desgaste, bool esperado) =>
        Assert.Equal(esperado, new Neumatico(2.3m, desgaste).NecesitaCambio);

    [Fact]
    public void LeerUnNeumaticoDelCoche_DaUnaCopia()
    {
        Coche coche = new("Toyota", "Corolla", 180m, 4, 140m, "Híbrido", "Delantera");
        coche.CambiarNeumatico(0, new Neumatico(1.5m, 10));

        Neumatico leido = coche.Neumaticos[0];
        _ = leido.Inflado();

        Assert.Equal(1.5m, coche.Neumaticos[0].PresionBar);
    }

    [Fact]
    public void InflarTodos_EscribeEnElArrayDelCoche()
    {
        Coche coche = new("Toyota", "Corolla", 180m, 4, 140m, "Híbrido", "Delantera");
        coche.CambiarNeumatico(2, new Neumatico(1.5m, 10));

        coche.InflarTodos();

        Assert.All(coche.Neumaticos, n => Assert.Equal(Neumatico.PresionRecomendada, n.PresionBar));
        Assert.Equal(10, coche.Neumaticos[2].DesgastePorcentaje);
    }

    [Fact]
    // Devolver el array como IReadOnlyList dejaría escribir con un cast: es la MISMA referencia.
    public void Neumaticos_NoSePuedeModificarDesdeFuera()
    {
        Coche coche = new();
        Assert.Equal(4, coche.Neumaticos.Count);
        Assert.False(coche.Neumaticos is Neumatico[]);
    }
}
