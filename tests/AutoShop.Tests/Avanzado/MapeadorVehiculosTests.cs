using AutoShop.Data;
using AutoShop.Store;

namespace AutoShop.Tests.Avanzado;

// Avanzado 06 · La conversión fila ↔ dominio se prueba SIN base de datos (es código puro).
// Lo que necesita MySQL de verdad (SQL, tipos de columna, transacciones) se prueba en la lección 10 con Docker.
public class MapeadorVehiculosTests
{
    private static readonly Matricula Clave = Matricula.Parse("1234 BCD");

    [Fact]
    public void Coche_IdaYVuelta_ConservaSusDatosYElPropietario()
    {
        Coche coche = new("BMW", "M3", 250m, 4, 480m, "Gasolina", "Trasera")
        {
            Propietario = new Cliente("12345678Z", "Ana", "ana@example.com"),
        };

        Coche leido = Assert.IsType<Coche>(MapeadorVehiculos.ADominio(MapeadorVehiculos.AFila(Clave, coche)));

        Assert.Equal(coche.MostrarInformacion(), leido.MostrarInformacion());
        Assert.Equal(coche.Propietario, leido.Propietario);
        Assert.Equal("ana@example.com", leido.Propietario!.Email);
        Assert.Equal("es-ES", leido.Propietario.Idioma.Name);   // Avanzado 14: sin indicarlo, el idioma por defecto
    }

    [Fact]
    public void Moto_IdaYVuelta_ConservaLaCilindrada()
    {
        Moto moto = new("Ducati", "Monster", 250m, 2, 111m, "Gasolina", 937);

        FilaVehiculo fila = MapeadorVehiculos.AFila(Clave, moto);
        Moto leida = Assert.IsType<Moto>(MapeadorVehiculos.ADominio(fila));

        Assert.Equal("Moto", fila.Tipo);
        Assert.Null(fila.Traccion);
        Assert.Equal(937, leida.Cilindrada);
    }

    [Fact]
    public void Camion_IdaYVuelta_RestauraLaCargaPasandoPorLasReglas()
    {
        Camion camion = new("Volvo", "FH16", 120m, 750m, "Diésel", 20_000m, 3);
        camion.Cargar(8_500m);

        Camion leido = Assert.IsType<Camion>(MapeadorVehiculos.ADominio(MapeadorVehiculos.AFila(Clave, camion)));

        Assert.Equal(8_500m, leido.CargaActual);
        Assert.Equal(3, leido.NumeroEjes);
    }

    [Fact]
    public void Fila_ConCargaMayorQueLaCapacidad_NoSeConvierteEnUnCamionImposible()
    {
        FilaVehiculo fila = MapeadorVehiculos.AFila(Clave, new Camion("Volvo", "FH16", 120m, 750m, "Diésel", 1_000m, 2))
            with { CargaActual = 5_000m };

        Assert.Throws<CargaExcedidaException>(() => MapeadorVehiculos.ADominio(fila));
    }

    [Fact]
    public void Fila_DeTipoDesconocido_Lanza()
    {
        FilaVehiculo fila = MapeadorVehiculos.AFila(Clave, new Coche()) with { Tipo = "Tractor" };

        Assert.Throws<InvalidOperationException>(() => MapeadorVehiculos.ADominio(fila));
    }

    [Fact]
    public void Moto_SinCilindradaEnLaFila_Lanza()
    {
        FilaVehiculo fila = MapeadorVehiculos.AFila(Clave, new Moto("Ducati", "Monster", 250m, 2, 111m, "Gasolina", 937))
            with { Cilindrada = null };

        Assert.Throws<InvalidOperationException>(() => MapeadorVehiculos.ADominio(fila));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Repositorio_SinCadenaDeConexion_Lanza(string cadena) =>
        Assert.Throws<ArgumentException>(() => new RepositorioVehiculosMySql(cadena));

    // Avanzado 14 · El idioma viaja como NOMBRE de cultura y vuelve como la misma cultura.
    [Fact]
    public void Propietario_IdaYVuelta_ConservaElIdioma()
    {
        Coche coche = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera")
        {
            Propietario = new Cliente("12345678Z", "Ana") { Idioma = System.Globalization.CultureInfo.GetCultureInfo("pt-PT") },
        };

        FilaVehiculo fila = MapeadorVehiculos.AFila(Clave, coche);

        Assert.Equal("pt-PT", fila.PropietarioIdioma);
        Assert.Same(System.Globalization.CultureInfo.GetCultureInfo("pt-PT"), MapeadorVehiculos.ADominio(fila).Propietario?.Idioma);
    }
}
