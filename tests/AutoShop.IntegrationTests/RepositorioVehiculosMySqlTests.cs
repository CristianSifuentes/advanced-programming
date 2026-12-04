using AutoShop.Data;
using AutoShop.Store;
using MySqlConnector;

namespace AutoShop.IntegrationTests;

// Avanzado 10 · Lo que los tests unitarios NO pueden ver: el SQL, los tipos de las columnas, las claves ajenas,
// las transacciones y el driver. MapeadorVehiculosTests ya prueba la conversión fila ↔ objeto sin base de datos;
// aquí se prueba que lo que se escribe en MySQL se lee igual.
[Collection(ColeccionMySql.Nombre)]
[Trait("Categoria", "Integracion")]
public sealed class RepositorioVehiculosMySqlTests(BaseDeDatosMySql baseDeDatos) : TestConMySql(baseDeDatos)
{
    private RepositorioVehiculosMySql Repositorio => new(BaseDeDatos.CadenaConexion);

    public static TheoryData<VehiculoMotorizado> Vehiculos() => new()
    {
        new Coche("BMW", "M3", 250m, 4, 480m, "Gasolina", "Trasera"),
        new Moto("Ducati", "Monster", 250m, 2, 111m, "Gasolina", 937),
        CamionCargado(),
    };

    private static Camion CamionCargado()
    {
        Camion camion = new("Volvo", "FH16", 120m, 750m, "Diésel", 20_000m, 3);
        camion.Cargar(8_500.5m);
        return camion;
    }

    [Theory]
    [MemberData(nameof(Vehiculos))]
    public async Task RegistrarYBuscar_DevuelveElMismoVehiculo(VehiculoMotorizado vehiculo)
    {
        await Repositorio.RegistrarAsync("1234 BCD", vehiculo);

        VehiculoMotorizado? leido = await Repositorio.BuscarAsync("1234 BCD");

        Assert.NotNull(leido);
        Assert.NotSame(vehiculo, leido);
        Assert.IsType(vehiculo.GetType(), leido);
        Assert.Equal(vehiculo.MostrarInformacion(), leido.MostrarInformacion());   // decimales incluidos (DECIMAL, no FLOAT)
    }

    [Fact]
    public async Task Camion_ConservaLaCargaConDecimales()
    {
        await Repositorio.RegistrarAsync("1234 BCD", CamionCargado());

        Camion leido = Assert.IsType<Camion>(await Repositorio.BuscarAsync("1234 BCD"));

        Assert.Equal(8_500.5m, leido.CargaActual);
    }

    [Fact]
    public async Task Buscar_NormalizaLaMatricula()
    {
        await Repositorio.RegistrarAsync("1234-bcd", new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));

        Assert.NotNull(await Repositorio.BuscarAsync("1234 BCD"));
        Assert.NotNull(await Repositorio.BuscarAsync("1234bcd"));
    }

    [Theory]
    [InlineData("0000 BBB")]   // válida pero no registrada
    [InlineData("no vale")]     // inválida: ni llega a la base de datos
    public async Task Buscar_SinVehiculo_DevuelveNull(string matricula) =>
        Assert.Null(await Repositorio.BuscarAsync(matricula));

    [Fact]
    public async Task RegistrarDosVeces_ActualizaEnLugarDeDuplicar()
    {
        await Repositorio.RegistrarAsync("1234 BCD", new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));
        await Repositorio.RegistrarAsync("1234 BCD", new Coche("Seat", "León FR", 230m, 4, 190m, "Gasolina", "Delantera"));

        VehiculoMotorizado? leido = await Repositorio.BuscarAsync("1234 BCD");

        Assert.Equal("León FR", leido?.Modelo);
        Assert.Equal(1, await BaseDeDatos.ContarAsync("vehiculos"));
    }

    [Fact]
    public async Task Propietario_SeGuardaYUnEmailNuloNoBorraElQueHabia()
    {
        Coche coche = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera")
        {
            Propietario = new Cliente("12345678z", "Ana", "ana@example.com"),
        };
        await Repositorio.RegistrarAsync("1234 BCD", coche);

        coche.Propietario = new Cliente("12345678Z", "Ana García");   // mismo NIF, sin email
        await Repositorio.RegistrarAsync("1234 BCD", coche);

        Cliente? propietario = (await Repositorio.BuscarAsync("1234 BCD"))?.Propietario;
        Assert.Equal("Ana García", propietario?.Nombre);
        Assert.Equal("ana@example.com", propietario?.Email);   // COALESCE en el ON DUPLICATE KEY UPDATE
        Assert.Equal("es-ES", propietario?.Idioma.Name);
        Assert.Equal(1, await BaseDeDatos.ContarAsync("clientes"));
    }

    // Avanzado 14 · El idioma del cliente se guarda y se lee (columna clientes.idioma).
    [Fact]
    public async Task Propietario_ConservaSuIdioma()
    {
        Coche coche = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera")
        {
            Propietario = new Cliente("12345678Z", "Ana") { Idioma = System.Globalization.CultureInfo.GetCultureInfo("pt-PT") },
        };
        await Repositorio.RegistrarAsync("1234 BCD", coche);

        Assert.Equal("pt-PT", (await Repositorio.BuscarAsync("1234 BCD"))?.Propietario?.Idioma.Name);
    }

    // La transacción: el cliente se inserta, el vehículo falla (marca demasiado larga para VARCHAR(60) en modo
    // estricto) y el Rollback deshace TAMBIÉN el cliente. Sin transacción quedaría un cliente sin vehículo.
    [Fact]
    public async Task Registrar_SiFallaElVehiculo_NoQuedaElCliente()
    {
        Coche coche = new(new string('X', 61), "León", 220m, 4, 150m, "Gasolina", "Delantera")
        {
            Propietario = new Cliente("12345678Z", "Ana"),
        };

        MySqlException error = await Assert.ThrowsAsync<MySqlException>(() => Repositorio.RegistrarAsync("1234 BCD", coche));

        Assert.Equal(MySqlErrorCode.DataTooLong, error.ErrorCode);
        Assert.Equal(0, await BaseDeDatos.ContarAsync("clientes"));
        Assert.Equal(0, await BaseDeDatos.ContarAsync("vehiculos"));
    }

    // La clave ajena la impone MySQL: ningún test unitario con un repositorio en memoria lo habría detectado.
    [Fact]
    public async Task GuardarInspeccion_DeUnVehiculoQueNoExiste_LoRechazaLaClaveAjena()
    {
        MySqlException error = await Assert.ThrowsAsync<MySqlException>(
            () => Repositorio.GuardarInspeccionAsync("0000 BBB", true, DateTimeOffset.UtcNow));

        Assert.Equal(MySqlErrorCode.NoReferencedRow2, error.ErrorCode);
    }

    // DATETIME(6) guarda microsegundos y sin zona: el repositorio convierte a UTC al escribir y marca UTC al leer.
    [Fact]
    public async Task Historial_GuardaLaFechaEnUtcConMicrosegundosYOrdenado()
    {
        await Repositorio.RegistrarAsync("1234 BCD", new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));
        DateTimeOffset enMadrid = new(2026, 3, 1, 10, 30, 15, 123, 456, TimeSpan.FromHours(1));
        DateTimeOffset antes = enMadrid.AddDays(-7);

        await Repositorio.GuardarInspeccionAsync("1234 BCD", false, enMadrid);
        await Repositorio.GuardarInspeccionAsync("1234 BCD", true, antes);   // se inserta después, pero es anterior

        IReadOnlyList<(DateTimeOffset Fecha, bool Aprobado)> historial = await Repositorio.HistorialAsync("1234 BCD");

        Assert.Equal([(antes, true), (enMadrid, false)], historial);   // DateTimeOffset compara el INSTANTE
        Assert.All(historial, h => Assert.Equal(TimeSpan.Zero, h.Fecha.Offset));
    }

    [Fact]
    public async Task Buscar_ConElTokenYaCancelado_NoConsulta()
    {
        using CancellationTokenSource cancelado = new();
        await cancelado.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Repositorio.BuscarAsync("1234 BCD", cancelado.Token));
    }

    // Avanzado 12 · La secuencia asíncrona de MySQL: en orden y liberando la conexión al cortar el recorrido.
    [Fact]
    public async Task MatriculasAsync_DevuelveTodasEnOrdenYAlCortarLiberaLaConexion()
    {
        foreach (string matricula in new[] { "3333 BCD", "1111 BCD", "2222 BCD" })
        {
            await Repositorio.RegistrarAsync(matricula, new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));
        }

        List<string> todas = [];
        await foreach (string matricula in Repositorio.MatriculasAsync())
        {
            todas.Add(matricula);
        }

        Assert.Equal(["1111 BCD", "2222 BCD", "3333 BCD"], todas);

        // Cortar con break muchas más veces que el tamaño del pool (100): si el lector no se liberara al cortar,
        // las conexiones se agotarían y esto acabaría con un timeout.
        for (int i = 0; i < 150; i++)
        {
            await foreach (string _ in Repositorio.MatriculasAsync())
            {
                break;
            }
        }
    }
}
