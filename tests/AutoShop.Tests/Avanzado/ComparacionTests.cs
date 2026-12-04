using System.Collections.Immutable;
using AutoShop.Store;
using AutoShop.Store.Comparacion;
using AutoShop.Store.Presupuestos;

namespace AutoShop.Tests.Avanzado;

// Avanzado 16 · Igualdad por referencia, por valor y "a medida"; orden natural y orden a medida.
public class ComparacionTests
{
    private static readonly DateTimeOffset Hoy = new(2026, 5, 4, 9, 0, 0, TimeSpan.Zero);

    private static InformeInspeccion Informe(params string[] defectos) =>
        new("1234 BCD", defectos.Length == 0, Hoy, defectos.Length == 0 ? null : Hoy.AddDays(30), [.. defectos]);

    // --- Records con colecciones ---

    [Fact]
    public void InformesConLosMismosDefectos_SonIgualesYTienenElMismoHash()
    {
        InformeInspeccion uno = Informe("Frenos", "Luces");
        InformeInspeccion otro = Informe("Frenos", "Luces");

        Assert.NotSame(uno.Defectos, otro.Defectos);   // cada uno con su lista...
        Assert.Equal(uno, otro);                       // ...y aun así iguales
        Assert.True(uno == otro);                      // el == de un record llama a Equals
        Assert.Equal(uno.GetHashCode(), otro.GetHashCode());
        Assert.Single(new HashSet<InformeInspeccion> { uno, otro });
    }

    [Fact]
    public void InformesConDefectosEnOtroOrden_NoSonIguales() =>
        Assert.NotEqual(Informe("Frenos", "Luces"), Informe("Luces", "Frenos"));

    [Fact]
    public void Presupuestos_ConLasMismasLineas_SonIguales()
    {
        Presupuesto uno = new Presupuesto { Vehiculo = "Seat León" }.ConLinea("Frenos", 82.5m).ConLinea("Aceite", 27.5m);
        Presupuesto otro = new Presupuesto { Vehiculo = "Seat León" }.ConLinea("Frenos", 82.5m).ConLinea("Aceite", 27.5m);

        Assert.NotSame(uno.Lineas, otro.Lineas);
        Assert.Equal(uno, otro);
        Assert.Equal(uno.GetHashCode(), otro.GetHashCode());
        Assert.NotEqual(uno, otro.ConDescuento(0.1m));
    }

    // El record generado (sin el Equals a mano) NO compararía el contenido de la lista: así se ve el problema.
    private sealed record InformeIngenuo(string Matricula, IReadOnlyList<string> Defectos);

    [Fact]
    public void RecordGenerado_ComparaLasListasPorReferencia() =>
        Assert.NotEqual(new InformeIngenuo("1234 BCD", ["Frenos"]), new InformeIngenuo("1234 BCD", ["Frenos"]));

    // --- Diferencias entre dos versiones ---

    [Fact]
    public void Diferencias_EmparejaPorConceptoNoPorPosicion()
    {
        Presupuesto aceptado = new Presupuesto { Vehiculo = "Seat León" }.ConLinea("Frenos", 82.5m).ConLinea("Aceite", 27.5m).ConLinea("Filtro", 12m);
        Presupuesto nuevo = new Presupuesto { Vehiculo = "Seat León" }.ConLinea("aceite", 27.5m).ConLinea("Frenos", 95m).ConLinea("Embrague", 600m)
            .ConDescuento(0.05m);

        Assert.Equal(
            [
                new CambioPresupuesto("Frenos", 82.5m, 95m),
                new CambioPresupuesto("Filtro", 12m, null),
                new CambioPresupuesto("Embrague", null, 600m),
                new CambioPresupuesto("Descuento", 0m, 0.05m),
            ],
            aceptado.Diferencias(nuevo));
        Assert.Empty(aceptado.Diferencias(aceptado with { }));
    }

    // --- Orden natural: Matricula ---

    [Fact]
    public void Matricula_OrdenaPorAntiguedadLetrasPrimero()
    {
        Matricula[] matriculas = [Matricula.Parse("0001 BBC"), Matricula.Parse("9999 BBB"), Matricula.Parse("0000 BBC"), Matricula.Parse("5000 BBB")];

        Assert.Equal(["5000 BBB", "9999 BBB", "0000 BBC", "0001 BBC"], matriculas.Order().Select(m => m.Valor));
        Assert.True(Matricula.Parse("9999 BBB") < Matricula.Parse("0000 BBC"));   // el texto diría lo contrario
        Assert.True(string.CompareOrdinal("9999 BBB", "0000 BBC") > 0);
    }

    [Fact]
    public void Matricula_OrdenCoherenteConIgualdad()
    {
        Matricula a = Matricula.Parse("1234-bcd");
        Matricula b = Matricula.Parse("1234 BCD");

        Assert.Equal(a, b);
        Assert.Equal(0, a.CompareTo(b));
        Assert.True(a <= b && a >= b);
        Assert.True(default(Matricula) < a);   // la "vacía" va la primera, sin lanzar
        Assert.Throws<ArgumentException>(() => a.CompareTo("1234 BCD"));   // IComparable no genérico: solo Matricula
    }

    // --- Comparadores a medida ---

    [Fact]
    public void MismoModelo_DistinctIgnoraMayusculasPeroNoCambiaLaIdentidad()
    {
        Coche uno = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera");
        Coche otro = new("SEAT", "león", 190m, 4, 110m, "Diésel", "Delantera");
        Moto moto = new("Ducati", "Monster", 250m, 2, 111m, "Gasolina", 937);

        Assert.Equal(2, new VehiculoMotorizado[] { uno, otro, moto }.Distinct(ComparadoresVehiculos.MismoModelo).Count());
        Assert.NotEqual<VehiculoMotorizado>(uno, otro);   // como ENTIDADES siguen siendo dos coches distintos
        Assert.Equal(ComparadoresVehiculos.MismoModelo.GetHashCode(uno), ComparadoresVehiculos.MismoModelo.GetHashCode(otro));
    }

    [Fact]
    public void PorMarcaYModelo_Ordena()
    {
        List<VehiculoMotorizado> vehiculos =
        [
            new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"),
            new Moto("Ducati", "Monster", 250m, 2, 111m, "Gasolina", 937),
            new Coche("seat", "Ibiza", 190m, 4, 95m, "Gasolina", "Delantera"),
        ];

        vehiculos.Sort(ComparadoresVehiculos.PorMarcaYModelo);

        Assert.Equal(["Monster", "Ibiza", "León"], vehiculos.Select(v => v.Modelo));
    }

    // --- En los tests: comparar la ESTRUCTURA sin depender de Equals ---

    [Fact]
    public void AssertEquivalent_ComparaPropiedadesSinNecesitarEquals()
    {
        Coche coche = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera");

        // Coche no sobrescribe Equals (es una entidad), pero un test puede querer "¿tiene estos datos?".
        Assert.Equivalent(new { Marca = "Seat", Modelo = "León", PotenciaMotor = 150m }, coche);
        Assert.Equivalent(ImmutableList.Create("Frenos", "Luces"), new[] { "Frenos", "Luces" });
    }
}
