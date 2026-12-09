using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using AutoShop.Api;
using AutoShop.Api.Diagnostico;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AutoShop.Tests.Avanzado;

// Avanzado 24 · La medida en la que se apoya la lección: el tiempo de CPU del proceso. Esperar (await Task.Delay) no
// lo gasta; calcular, sí. Las comparaciones grandes (síncrono frente a asíncrono bajo carga) están en la demo:
// dependen de la máquina y en un test serían inestables.
//
// El tiempo de CPU es del PROCESO entero: con otros tests ejecutándose a la vez, su CPU se colaría en la medida.
// DisableParallelization: esta colección se ejecuta sola, cuando las demás han terminado.
[Collection(nameof(CpuSincronoAsincronoTests))]
public class CpuSincronoAsincronoTests
{
    [Fact]
    public void PorcentajeCpu_EsCpuEntreTiempoReal()
    {
        InstantaneaProceso antes = new(TimeSpan.FromSeconds(10), 20, 8, 0, 0);
        InstantaneaProceso despues = antes with { Cpu = TimeSpan.FromSeconds(13) };

        Assert.Equal(150, despues.PorcentajeCpuDesde(antes, TimeSpan.FromSeconds(2)));   // núcleo y medio
        Assert.Equal(0, despues.PorcentajeCpuDesde(antes, TimeSpan.Zero));
    }

    [Fact]
    public async Task Esperar_NoGastaCpu_Calcular_Si()
    {
        TimeSpan cpuEsperando = await CpuDelHiloAsync(async () => await Task.Delay(200));
        TimeSpan cpuCalculando = await CpuDelHiloAsync(() =>
        {
            Stopwatch reloj = Stopwatch.StartNew();
            double x = 0;
            while (reloj.ElapsedMilliseconds < 200)
            {
                x += Math.Sqrt(x + 1);
            }

            GC.KeepAlive(x);
            return Task.CompletedTask;
        });

        Assert.True(cpuCalculando > TimeSpan.FromMilliseconds(100), $"calculando: {cpuCalculando}");
        Assert.True(cpuEsperando < cpuCalculando / 4, $"esperando: {cpuEsperando}, calculando: {cpuCalculando}");
    }

    // Tiempo de CPU de todo el proceso entre antes y después.
    private static async Task<TimeSpan> CpuDelHiloAsync(Func<Task> trabajo)
    {
        InstantaneaProceso antes = InstantaneaProceso.Tomar();
        await trabajo();
        return InstantaneaProceso.Tomar().Cpu - antes.Cpu;
    }

    [Fact]
    public async Task Api_DiagnosticoProceso()
    {
        await using WebApplicationFactory<TallerEnVivo> fabrica = new();

        JsonElement json = await fabrica.CreateClient().GetFromJsonAsync<JsonElement>("/diagnostico/proceso");

        Assert.True(json.GetProperty("hilosProceso").GetInt32() > 0);
        Assert.True(json.GetProperty("memoriaBytes").GetInt64() > 0);
        Assert.NotNull(json.GetProperty("cpu").GetString());
    }
}

[CollectionDefinition(nameof(CpuSincronoAsincronoTests), DisableParallelization = true)]
public sealed class ColeccionCpuSinParalelismo;
