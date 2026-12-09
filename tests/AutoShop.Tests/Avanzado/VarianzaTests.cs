using AutoShop.Store;
using AutoShop.Store.Inspeccion;

namespace AutoShop.Tests.Avanzado;

// Avanzado 04 · Covarianza y contravarianza en el dominio.
public class VarianzaTests
{
    private static Moto Ducati() => new("Ducati", "Monster", 250m, 2, 111m, "Gasolina", 937);

    private static Moto Vespa() => new("Vespa", "Primavera", 90m, 2, 4m, "Gasolina", 50);

    [Fact]
    public void IRevision_EsContravariante()
    {
        IRevision<VehiculoMotorizado> general = new RevisionGeneral(new Inspector());

        IRevision<Moto> paraMotos = general;

        Assert.Same(general, paraMotos);
        Assert.True(typeof(IRevision<>).GetGenericArguments()[0].GenericParameterAttributes
            .HasFlag(System.Reflection.GenericParameterAttributes.Contravariant));
    }

    [Fact]
    public void GarajeDeMotos_AceptaUnaRevisionDeVehiculos()
    {
        Garaje<Moto> garaje = new("Motos", 2);
        garaje.Aparcar(Ducati());

        IReadOnlyList<(Moto Vehiculo, IReadOnlyList<string> Defectos)> resultado = garaje.RevisarTodos(new RevisionGeneral(new Inspector(ReglasInspeccion.Basicas)));

        Assert.Empty(Assert.Single(resultado).Defectos);
    }

    [Fact]
    public void RevisionMoto_DetectaEvaluacionSuspendida()
    {
        Garaje<Moto> garaje = new("Motos", 2);
        Moto vespa = Vespa();
        vespa.Evaluar(false, "Frenos");
        garaje.Aparcar(vespa);

        (Moto moto, IReadOnlyList<string> defectos) = Assert.Single(garaje.RevisarTodos(new RevisionMoto()));

        Assert.Same(vespa, moto);
        Assert.Contains("Frenos", Assert.Single(defectos), StringComparison.Ordinal);
    }

    [Fact]
    public void ComparadorDeVehiculos_OrdenaUnaListaDeMotos()
    {
        List<Moto> motos = [Ducati(), Vespa()];

        motos.Sort(ComparadorPorPotencia.Instancia);

        Assert.Equal(["Vespa", "Ducati"], motos.Select(m => m.Marca));
    }

    [Fact]
    public void ComparadorPorPotencia_PoneLosNullPrimero()
    {
        Assert.True(ComparadorPorPotencia.Instancia.Compare(null, Ducati()) < 0);
        Assert.Equal(0, ComparadorPorPotencia.Instancia.Compare(null, null));
    }

    [Fact]
    public void ArrayCovariante_FallaAlEscribirUnTipoIncompatible()
    {
        VehiculoMotorizado[] vehiculos = new Moto[1];

        Assert.Throws<ArrayTypeMismatchException>(() => vehiculos[0] = new Coche());
    }
}
