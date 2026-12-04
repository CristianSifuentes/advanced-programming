using AutoShop.Store;
using AutoShop.Store.Extensions;

namespace AutoShop.Tests;

// Lección 33: bloques 'extension' de C# 14.
public class ExtensionMembersTests
{
    [Fact]
    public void ExtrasDisponibles_SonLosOchoBitsSueltos()
    {
        Assert.Equal(8, Equipamiento.ExtrasDisponibles.Count);
        Assert.DoesNotContain(Equipamiento.PackConfort, Equipamiento.ExtrasDisponibles);
    }

    [Fact]
    public void OperadorMas_UneExtras() =>
        Assert.Equal(Equipamiento.Navegador | Equipamiento.TechoSolar, Equipamiento.Navegador + Equipamiento.TechoSolar);

    [Fact]
    public void LaLlamadaEstaticaClasica_SigueFuncionando() =>
        Assert.True(EquipamientoExtensions.TieneAlguno(Equipamiento.PackConfort, Equipamiento.ControlCrucero));

    [Fact]
    public void Flota_DeLaMarca_ConservaElTipo()
    {
        List<Moto> motos = [new("BMW", "R 12", 200m, 2, 95m, "Gasolina", 1170), new("KTM", "Duke", 200m, 2, 100m, "Gasolina", 890)];

        IEnumerable<Moto> bmw = motos.DeLaMarca("BMW");

        Assert.Equal(1170, Assert.Single(bmw).Cilindrada);
    }

    [Fact]
    public void Flota_PropiedadesCalculadas()
    {
        List<Coche> coches = [new("A", "1", 100m, 4, 80m, "Gasolina", "Delantera"), new("B", "2", 200m, 4, 120m, "Gasolina", "Delantera")];

        Assert.False(coches.EstaVacia);
        Assert.Equal(150m, coches.VelocidadMaximaMedia);
        Assert.Equal(200m, coches.PotenciaTotal);
        Assert.True(new List<Coche>().EstaVacia);
        Assert.Equal(0m, new List<Coche>().VelocidadMaximaMedia);
    }
}
