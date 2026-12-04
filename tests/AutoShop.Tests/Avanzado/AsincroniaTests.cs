using AutoShop.Store;
using AutoShop.Store.Inspeccion;
using AutoShop.Tests.Dobles;

namespace AutoShop.Tests.Avanzado;

// Avanzado 07 · Comportamiento asíncrono del servicio: concurrencia limitada, orden, cancelación y errores.
// Las esperas son de pocos milisegundos (RepositorioConLatencia): los tests siguen siendo rápidos.
public class AsincroniaTests
{
    private static readonly string[] Matriculas = ["1111 BCD", "2222 BCD", "3333 BCD", "4444 BCD", "5555 BCD"];

    private static (RepositorioConLatencia Repositorio, ServicioInspeccion Servicio) Montar(TimeSpan latencia)
    {
        RepositorioVehiculosEnMemoria memoria = new();
        foreach (string matricula in Matriculas)
        {
            memoria.Registrar(matricula, new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));
        }

        RepositorioConLatencia lento = new(memoria, latencia);
        return (lento, new ServicioInspeccion(lento, new NotificadorEspia(), TimeProvider.System));
    }

    [Fact]
    public async Task InspeccionarVarias_NoSuperaElMaximoEnParalelo()
    {
        (RepositorioConLatencia repositorio, ServicioInspeccion servicio) = Montar(TimeSpan.FromMilliseconds(20));

        await servicio.InspeccionarVariasAsync(Matriculas, new Inspector(), "a@example.com", maximoEnParalelo: 2);

        Assert.InRange(repositorio.MaximoEnCurso, 1, 2);
    }

    [Fact]
    public async Task InspeccionarVarias_DevuelveLosInformesEnElOrdenDeEntrada()
    {
        (_, ServicioInspeccion servicio) = Montar(TimeSpan.FromMilliseconds(5));

        IReadOnlyList<InformeInspeccion> informes = await servicio.InspeccionarVariasAsync(Matriculas, new Inspector(), "a@example.com");

        Assert.Equal(Matriculas, informes.Select(i => i.Matricula));
    }

    [Fact]
    public async Task InspeccionarVarias_ConElTokenCancelado_LanzaOperationCanceled()
    {
        (_, ServicioInspeccion servicio) = Montar(TimeSpan.FromSeconds(5));
        using CancellationTokenSource cancelacion = new(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => servicio.InspeccionarVariasAsync(Matriculas, new Inspector(), "a@example.com", 1, cancelacion.Token));
    }

    [Fact]
    public async Task InspeccionarVarias_SiUnaFalla_ElErrorLlegaAlLlamador()
    {
        (_, ServicioInspeccion servicio) = Montar(TimeSpan.FromMilliseconds(1));

        await Assert.ThrowsAsync<VehiculoNoEncontradoException>(
            () => servicio.InspeccionarVariasAsync(["1111 BCD", "0000 XXX"], new Inspector(), "a@example.com"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InspeccionarVarias_MaximoNoPositivo_Lanza(int maximo)
    {
        (_, ServicioInspeccion servicio) = Montar(TimeSpan.Zero);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => servicio.InspeccionarVariasAsync(Matriculas, new Inspector(), "a@example.com", maximo));
    }

    [Fact]
    public async Task RepositorioEnMemoria_DevuelveTasksYaCompletados()
    {
        RepositorioVehiculosEnMemoria repositorio = new();
        repositorio.Registrar("1234 BCD", new Coche());

        Task<VehiculoMotorizado?> tarea = repositorio.BuscarAsync("1234-bcd");

        Assert.True(tarea.IsCompletedSuccessfully);
        Assert.NotNull(await tarea);
    }

    [Fact]
    public async Task RepositorioEnMemoria_ConTokenYaCancelado_DevuelveTaskCancelado()
    {
        using CancellationTokenSource cancelacion = new();
        await cancelacion.CancelAsync();

        Task<VehiculoMotorizado?> tarea = new RepositorioVehiculosEnMemoria().BuscarAsync("1234 BCD", cancelacion.Token);

        Assert.True(tarea.IsCanceled);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => tarea);
    }
}
