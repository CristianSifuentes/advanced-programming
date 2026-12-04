using AutoShop.Store;
using AutoShop.Store.Inspeccion;
using AutoShop.Tests.Dobles;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace AutoShop.Tests.Avanzado;

// Avanzado 17 · Los logs también se prueban: son el único rastro cuando algo falla en producción.
// FakeLogger (Microsoft.Extensions.Diagnostics.Testing) guarda cada registro con su nivel, EventId, mensaje,
// propiedades y ámbitos, para comprobarlos con Assert normales.
public class LogsTests
{
    private static readonly DateTimeOffset Hoy = new(2026, 5, 4, 9, 0, 0, TimeSpan.Zero);

    private static (ServicioInspeccion Servicio, FakeLogger<ServicioInspeccion> Registro) Montar(VehiculoMotorizado? vehiculo)
    {
        FakeLogger<ServicioInspeccion> registro = new();
        return (new ServicioInspeccion(new RepositorioStub(vehiculo), new NotificadorEspia(), new RelojFalso(Hoy), registro), registro);
    }

    private static Coche NuevoCoche() => new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera");

    [Fact]
    public async Task Inspeccion_RegistraUnEventoEstructurado()
    {
        (ServicioInspeccion servicio, FakeLogger<ServicioInspeccion> registro) = Montar(NuevoCoche());

        await servicio.InspeccionarAsync("1234-bcd", ["Frenos"], "ana@example.com");

        FakeLogRecord inspeccion = Assert.Single(registro.Collector.GetSnapshot(), r => r.Id.Id == 1001);
        Assert.Equal(LogLevel.Information, inspeccion.Level);
        Assert.Equal("Inspección registrada de 1234 BCD: aprobado False, 1 defecto(s)", inspeccion.Message);
        // Las PROPIEDADES, no solo el texto: es lo que permite buscar por matrícula en un sistema de logs.
        Assert.Equal("1234 BCD", inspeccion.GetStructuredStateValue("Matricula"));
        Assert.Equal("False", inspeccion.GetStructuredStateValue("Aprobado"));
    }

    [Fact]
    public async Task TodosLosLogsDeUnaInspeccion_LlevanElAmbitoConLaMatricula()
    {
        (ServicioInspeccion servicio, FakeLogger<ServicioInspeccion> registro) = Montar(NuevoCoche());

        await servicio.InspeccionarAsync("1234 BCD", ["Frenos"], "ana@example.com");

        IReadOnlyList<FakeLogRecord> registros = registro.Collector.GetSnapshot();
        Assert.Equal(2, registros.Count);   // inspección + aviso
        Assert.All(registros, r => Assert.Contains(
            r.Scopes.OfType<IEnumerable<KeyValuePair<string, object>>>().SelectMany(s => s),
            p => p.Key == "Matricula" && Equals(p.Value, "1234 BCD")));
    }

    [Fact]
    public async Task ElEmailNoSeRegistraEntero()
    {
        (ServicioInspeccion servicio, FakeLogger<ServicioInspeccion> registro) = Montar(NuevoCoche());

        await servicio.InspeccionarAsync("1234 BCD", ["Frenos"], "ana.garcia@example.com");

        FakeLogRecord aviso = Assert.Single(registro.Collector.GetSnapshot(), r => r.Id.Id == 1004);
        Assert.Equal(LogLevel.Debug, aviso.Level);
        Assert.Equal("a***@example.com", aviso.GetStructuredStateValue("Destinatario"));
        Assert.DoesNotContain(registro.Collector.GetSnapshot(), r => r.Message.Contains("ana.garcia", StringComparison.Ordinal));
    }

    [Fact]
    public async Task VehiculoQueNoExiste_SeRegistraComoAvisoAntesDeLanzar()
    {
        (ServicioInspeccion servicio, FakeLogger<ServicioInspeccion> registro) = Montar(null);

        await Assert.ThrowsAsync<VehiculoNoEncontradoException>(() => servicio.InspeccionarAsync("0000 BBB", [], "ana@example.com"));

        Assert.Equal(LogLevel.Warning, registro.LatestRecord.Level);
        Assert.Equal(1002, registro.LatestRecord.Id.Id);
    }

    [Fact]
    public async Task ElRailDeErrorTambienDejaRastro()
    {
        (ServicioInspeccion servicio, FakeLogger<ServicioInspeccion> registro) = Montar(NuevoCoche());

        Resultado<InformeInspeccion> resultado = await servicio.IntentarInspeccionarAsync("no vale", new Inspector(), "ana@example.com");

        Assert.False(resultado.Exito);
        Assert.Equal(1003, registro.LatestRecord.Id.Id);
        Assert.Contains("no es una matrícula válida", registro.LatestRecord.Message, StringComparison.Ordinal);
    }

    // Con el nivel Debug desactivado, el aviso no se registra (y el método generado ni siquiera formatea nada).
    [Fact]
    public async Task NivelMinimo_FiltraLosDebug()
    {
        FakeLogCollector colector = FakeLogCollector.Create(new FakeLogCollectorOptions());
        FakeLogger<ServicioInspeccion> registro = new(colector);
        registro.ControlLevel(LogLevel.Debug, enabled: false);
        ServicioInspeccion servicio = new(new RepositorioStub(NuevoCoche()), new NotificadorEspia(), new RelojFalso(Hoy), registro);

        await servicio.InspeccionarAsync("1234 BCD", ["Frenos"], "ana@example.com");

        Assert.DoesNotContain(colector.GetSnapshot(), r => r.Level == LogLevel.Debug);
        Assert.Single(colector.GetSnapshot());
    }

    [Fact]
    public async Task SinLogger_FuncionaIgual()
    {
        ServicioInspeccion servicio = new(new RepositorioStub(NuevoCoche()), new NotificadorEspia(), new RelojFalso(Hoy));   // NullLogger

        Assert.False((await servicio.InspeccionarAsync("1234 BCD", ["Frenos"], "ana@example.com")).Aprobado);
    }
}
