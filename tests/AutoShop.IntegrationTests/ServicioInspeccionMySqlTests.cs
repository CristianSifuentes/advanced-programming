using AutoShop.Data;
using AutoShop.Store;
using AutoShop.Store.Inspeccion;

namespace AutoShop.IntegrationTests;

// Avanzado 10 · De extremo a extremo: el servicio del dominio con el repositorio de MySQL, sin dobles salvo el
// notificador (enviar correos de verdad no es lo que se quiere probar) y el reloj (para fijar la fecha).
[Collection(ColeccionMySql.Nombre)]
[Trait("Categoria", "Integracion")]
public sealed class ServicioInspeccionMySqlTests(BaseDeDatosMySql baseDeDatos) : TestConMySql(baseDeDatos)
{
    private static readonly DateTimeOffset Hoy = new(2026, 5, 4, 9, 0, 0, TimeSpan.Zero);

    private readonly RepositorioVehiculosMySql _repositorio = new(baseDeDatos.CadenaConexion);

    private ServicioInspeccion NuevoServicio() => new(_repositorio, new NotificadorNulo(), new RelojFijo(Hoy));

    [Fact]
    public async Task Inspeccionar_GuardaElResultadoEnLaBaseDeDatos()
    {
        await _repositorio.RegistrarAsync("1234 BCD", new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));

        InformeInspeccion informe = await NuevoServicio().InspeccionarAsync("1234-bcd", ["Luz de freno fundida"], "dueno@example.com");

        Assert.False(informe.Aprobado);
        Assert.Equal([(Hoy, false)], await _repositorio.HistorialAsync("1234 BCD"));
    }

    [Fact]
    public async Task IntentarInspeccionar_SinVehiculo_SalePorElRailDeErrorSinTocarLaBaseDeDatos()
    {
        Resultado<InformeInspeccion> resultado = await NuevoServicio().IntentarInspeccionarAsync("0000 BBB", new Inspector(), "dueno@example.com");

        Assert.False(resultado.Exito);
        Assert.Equal(0, await BaseDeDatos.ContarAsync("inspecciones"));
    }

    // Varias inspecciones a la vez: cada una abre su conexión (del pool). Comprueba que el repositorio no comparte
    // estado entre llamadas concurrentes, algo que con el repositorio en memoria no se puede ver.
    [Fact]
    public async Task InspeccionarVarias_EnParalelo_GuardaTodas()
    {
        string[] matriculas = ["1111 BCD", "2222 BCD", "3333 BCD", "4444 BCD", "5555 BCD", "6666 BCD"];
        foreach (string matricula in matriculas)
        {
            await _repositorio.RegistrarAsync(matricula, new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));
        }

        IReadOnlyList<InformeInspeccion> informes = await NuevoServicio()
            .InspeccionarVariasAsync(matriculas, new Inspector(), "dueno@example.com", maximoEnParalelo: 3);

        Assert.Equal(matriculas, informes.Select(i => i.Matricula));
        Assert.Equal(matriculas.Length, await BaseDeDatos.ContarAsync("inspecciones"));
    }

    private sealed class NotificadorNulo : INotificador
    {
        public Task EnviarAsync(string destinatario, string mensaje, CancellationToken cancelacion = default) => Task.CompletedTask;
    }

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }
}
