using AutoShop.Store;
using AutoShop.Store.Agenda;
using AutoShop.Store.Inspeccion;
using AutoShop.Store.Recursos;
using AutoShop.Tests.Dobles;

namespace AutoShop.Tests.Avanzado;

// Avanzado 12 · yield: ejecución diferida, secuencias infinitas, yield break, Dispose al cortar y async streams.
public class YieldTests
{
    private static readonly TimeSpan Hora = TimeSpan.FromHours(1);
    private static readonly DateTime ViernesTarde = new(2026, 5, 8, 16, 30, 0);   // viernes

    [Fact]
    public void HuecosLibres_EsInfinitaPeroTakeSoloCalculaLosPedidos()
    {
        AgendaTaller agenda = new();

        DateTime[] huecos = [.. agenda.HuecosLibres(ViernesTarde, Hora).Take(3)];

        // 16:30 → el siguiente hueco del viernes es 17:00; sábado y domingo cerrado; lunes a las 8:00.
        Assert.Equal([new(2026, 5, 8, 17, 0, 0), new(2026, 5, 11, 8, 0, 0), new(2026, 5, 11, 9, 0, 0)], huecos);
    }

    [Fact]
    public void HuecosLibres_SaltaLosReservados()
    {
        AgendaTaller agenda = new();
        agenda.Reservar(new DateTime(2026, 5, 8, 17, 0, 0));

        Assert.Equal(new DateTime(2026, 5, 11, 8, 0, 0), agenda.HuecosLibres(ViernesTarde, Hora).First());
    }

    [Fact]
    public void HuecosDelDia_EnFinDeSemana_EsVaciaNoNull()
    {
        AgendaTaller agenda = new();

        Assert.Empty(agenda.HuecosDelDia(new DateOnly(2026, 5, 9), Hora));   // sábado: yield break
        Assert.Equal(10, agenda.HuecosDelDia(new DateOnly(2026, 5, 11), Hora).Count());   // 8:00 a 18:00
    }

    [Fact]
    public void Validacion_SaltaAlLlamarNoAlRecorrer()
    {
        AgendaTaller agenda = new();

        Assert.Throws<ArgumentOutOfRangeException>(() => agenda.HuecosLibres(ViernesTarde, TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => agenda.HuecosLibres(ViernesTarde, TimeSpan.FromHours(11)));
    }

    [Fact]
    public void EjecucionDiferida_VeLasReservasHechasDespuesDeLlamar()
    {
        AgendaTaller agenda = new();
        IEnumerable<DateTime> huecos = agenda.HuecosDelDia(new DateOnly(2026, 5, 11), Hora);   // aún no calcula nada

        agenda.Reservar(new DateTime(2026, 5, 11, 8, 0, 0));

        Assert.Equal(new DateTime(2026, 5, 11, 9, 0, 0), huecos.First());   // se calcula AHORA, con la reserva
        Assert.Equal(9, huecos.Count());   // y se vuelve a calcular en cada recorrido
    }

    [Fact]
    public void LeerAnotaciones_AlCortarConFirst_SueltaElFichero()
    {
        string ruta = FicheroConLineas("uno", "dos", "tres");
        try
        {
            Assert.Equal("uno", DiarioTaller.LeerAnotaciones(ruta).First());   // First libera el enumerador

            using FileStream exclusivo = new(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.None);   // no lanza
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    [Fact]
    public void LeerAnotaciones_EnumeradorSinDispose_DejaElFicheroAbierto()
    {
        string ruta = FicheroConLineas("uno", "dos");
        try
        {
            IEnumerator<string> enumerador = DiarioTaller.LeerAnotaciones(ruta).GetEnumerator();
            Assert.True(enumerador.MoveNext());

            Assert.Throws<IOException>(() => new FileStream(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.None).Dispose());

            enumerador.Dispose();   // ejecuta el finally del iterador: cierra el StreamReader
            using FileStream exclusivo = new(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    [Fact]
    public async Task MatriculasAsync_EnMemoria_VaEnOrdenYSeCancela()
    {
        RepositorioVehiculosEnMemoria repositorio = Flota("3333 BCD", "1111 BCD", "2222 BCD");

        List<string> todas = [];
        await foreach (string matricula in repositorio.MatriculasAsync())
        {
            todas.Add(matricula);
        }
        Assert.Equal(["1111 BCD", "2222 BCD", "3333 BCD"], todas);

        using CancellationTokenSource cancelacion = new();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (string matricula in repositorio.MatriculasAsync().WithCancellation(cancelacion.Token))
            {
                await cancelacion.CancelAsync();   // el token llega al iterador gracias a [EnumeratorCancellation]
            }
        });
    }

    [Fact]
    public async Task InspeccionarFlota_DevuelveUnResultadoPorVehiculoSinCortarseConLosErrores()
    {
        RepositorioVehiculosEnMemoria repositorio = Flota("1111 BCD", "2222 BCD");
        ServicioInspeccion servicio = new(repositorio, new NotificadorDummy(), new RelojFalso(DateTimeOffset.UnixEpoch));

        List<Resultado<InformeInspeccion>> resultados = [];
        await foreach (Resultado<InformeInspeccion> resultado in servicio.InspeccionarFlotaAsync(
            Secuencia("1111 BCD", "no vale", "2222 BCD"), new Inspector(), "flota@example.com"))
        {
            resultados.Add(resultado);
        }

        Assert.Equal([true, false, true], resultados.Select(r => r.Exito));
        Assert.Equal(2, repositorio.Historial.Count);
    }

    [Fact]
    public async Task InspeccionarFlota_AlHacerBreak_NoInspeccionaLasDemas()
    {
        RepositorioVehiculosEnMemoria repositorio = Flota("1111 BCD", "2222 BCD", "3333 BCD");
        ServicioInspeccion servicio = new(repositorio, new NotificadorDummy(), new RelojFalso(DateTimeOffset.UnixEpoch));

        await foreach (Resultado<InformeInspeccion> _ in servicio.InspeccionarFlotaAsync(repositorio.MatriculasAsync(), new Inspector(), "flota@example.com"))
        {
            break;
        }

        Assert.Single(repositorio.Historial);
    }

    [Fact]
    public void InspeccionarFlota_ValidaAlLlamar() =>
        Assert.Throws<ArgumentNullException>(() => new ServicioInspeccion(new RepositorioVehiculosEnMemoria(), new NotificadorDummy(), TimeProvider.System)
            .InspeccionarFlotaAsync(null!, new Inspector(), "flota@example.com"));

    private static RepositorioVehiculosEnMemoria Flota(params string[] matriculas)
    {
        RepositorioVehiculosEnMemoria repositorio = new();
        foreach (string matricula in matriculas)
        {
            repositorio.Registrar(matricula, new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));
        }
        return repositorio;
    }

    private static async IAsyncEnumerable<string> Secuencia(params string[] elementos)
    {
        foreach (string elemento in elementos)
        {
            await Task.Yield();   // como si cada una llegara por la red
            yield return elemento;
        }
    }

    private static string FicheroConLineas(params string[] lineas)
    {
        string ruta = Path.Combine(Path.GetTempPath(), $"anotaciones-{Guid.NewGuid():N}.log");
        File.WriteAllLines(ruta, lineas);
        return ruta;
    }
}
