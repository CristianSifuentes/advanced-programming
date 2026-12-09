using System.Net;
using AutoShop.Externos;
using AutoShop.Store.Campanas;
using AutoShop.Tests.Dobles;
using Microsoft.Extensions.DependencyInjection;

namespace AutoShop.Tests.Avanzado;

// Avanzado 22 · La caché de campañas: lo que justifica ValueTask (acierto síncrono y sin reservas de memoria) y lo
// que hace que una caché sea correcta (caducidad, una sola consulta por modelo, errores que no se guardan).
public class ValueTaskTests
{
    private static readonly DateTimeOffset Inicio = new(2026, 3, 2, 9, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Duracion = TimeSpan.FromMinutes(10);

    private static (CatalogoCampanasEnCache Cache, CatalogoContador Origen, RelojFalso Reloj) Montar()
    {
        CatalogoContador origen = new();
        RelojFalso reloj = new(Inicio);
        return (new CatalogoCampanasEnCache(() => origen, reloj, Duracion), origen, reloj);
    }

    [Fact]
    public async Task Acierto_SeCompletaSinEsperarYNoLlamaAlOrigen()
    {
        (CatalogoCampanasEnCache cache, CatalogoContador origen, _) = Montar();
        IReadOnlyList<CampanaRevision> primera = await cache.BuscarAsync("Seat", "León");

        ValueTask<IReadOnlyList<CampanaRevision>> segunda = cache.BuscarAsync("Seat", "León");

        Assert.True(segunda.IsCompletedSuccessfully);   // ya tiene el resultado: no hay nada que esperar
        Assert.Same(primera, await segunda);
        Assert.Equal(1, origen.Llamadas);
    }

    [Fact]
    public async Task Acierto_NoReservaMemoria()
    {
        (CatalogoCampanasEnCache cache, _, _) = Montar();
        await cache.BuscarAsync("Seat", "León");

        long antes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1_000; i++)
        {
            // await de un ValueTask ya completado: sigue en el acto, sin máquina de estados en el heap.
            await cache.BuscarAsync("Seat", "León");
        }

        // Con Task<T> serían 1.000 Task.FromResult: unos 72 KB. Con ValueTask<T>, nada.
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - antes);
    }

    [Fact]
    public async Task MarcaYModelo_SinDistinguirMayusculas()
    {
        (CatalogoCampanasEnCache cache, CatalogoContador origen, _) = Montar();

        await cache.BuscarAsync("Seat", "León");
        await cache.BuscarAsync("SEAT", "león");

        Assert.Equal(1, origen.Llamadas);
    }

    [Fact]
    public async Task AlCaducar_VuelveAPreguntar()
    {
        (CatalogoCampanasEnCache cache, CatalogoContador origen, RelojFalso reloj) = Montar();
        await cache.BuscarAsync("Seat", "León");

        reloj.Avanzar(Duracion - TimeSpan.FromSeconds(1));
        await cache.BuscarAsync("Seat", "León");
        reloj.Avanzar(TimeSpan.FromSeconds(2));
        await cache.BuscarAsync("Seat", "León");

        Assert.Equal(2, origen.Llamadas);
    }

    [Fact]
    public async Task CienPeticionesALaVez_UnaSolaConsulta()
    {
        (CatalogoCampanasEnCache cache, CatalogoContador origen, _) = Montar();
        origen.Bloquear();

        Task<IReadOnlyList<CampanaRevision>>[] peticiones = Enumerable.Range(0, 100)
            .Select(_ => Task.Run(async () => await cache.BuscarAsync("Seat", "León")))
            .ToArray();
        await Task.Delay(50);
        origen.Liberar();
        IReadOnlyList<CampanaRevision>[] resultados = await Task.WhenAll(peticiones);

        Assert.Equal(1, origen.Llamadas);
        Assert.All(resultados, r => Assert.Same(resultados[0], r));
    }

    [Fact]
    public async Task UnError_NoSeQuedaEnCache()
    {
        (CatalogoCampanasEnCache cache, CatalogoContador origen, _) = Montar();
        origen.FallarLaProxima();

        await Assert.ThrowsAsync<HttpRequestException>(() => cache.BuscarAsync("Seat", "León").AsTask());
        IReadOnlyList<CampanaRevision> campanas = await cache.BuscarAsync("Seat", "León");

        Assert.Single(campanas);
        Assert.Equal(2, origen.Llamadas);
    }

    [Fact]
    public async Task QuienCancelaDejaDeEsperar_PeroNoCancelaALosDemas()
    {
        (CatalogoCampanasEnCache cache, CatalogoContador origen, _) = Montar();
        origen.Bloquear();
        using CancellationTokenSource impaciente = new();

        ValueTask<IReadOnlyList<CampanaRevision>> cancelada = cache.BuscarAsync("Seat", "León", impaciente.Token);
        ValueTask<IReadOnlyList<CampanaRevision>> paciente = cache.BuscarAsync("Seat", "León");
        await impaciente.CancelAsync();
        origen.Liberar();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelada.AsTask());
        Assert.Single(await paciente);
    }

    [Fact]
    public async Task ConCache_ElContenedorHaceUnaSolaPeticionHttp()
    {
        ManejadorHttpFalso manejador = new(() => ManejadorHttpFalso.Json("""[{"codigo":"R-1","marca":"Seat","modelo":"León","descripcion":"Bomba de agua","desde":"2026-01-01"}]"""));
        ServiceCollection servicios = new();
        servicios.AddCatalogoCampanas(new Uri("https://campanas.example.com/v1"), cache: TimeSpan.FromMinutes(5))
            .ConfigurePrimaryHttpMessageHandler(() => manejador);
        await using ServiceProvider contenedor = servicios.BuildServiceProvider();

        for (int i = 0; i < 3; i++)
        {
            Assert.Single(await contenedor.GetRequiredService<ICatalogoCampanas>().BuscarAsync("Seat", "León"));
        }

        Assert.IsType<CatalogoCampanasEnCache>(contenedor.GetRequiredService<ICatalogoCampanas>());
        Assert.Single(manejador.Peticiones);
    }

    // Origen controlable: cuenta llamadas, puede quedarse esperando o fallar una vez.
    private sealed class CatalogoContador : ICatalogoCampanas
    {
        private readonly IReadOnlyList<CampanaRevision> _respuesta = [new("R-1", "Seat", "León", "Bomba de agua", new DateOnly(2026, 1, 1))];
        private TaskCompletionSource _puerta = CompletadaYa();
        private int _llamadas;
        private bool _fallar;

        public int Llamadas => Volatile.Read(ref _llamadas);

        private static TaskCompletionSource CompletadaYa()
        {
            TaskCompletionSource puerta = new();
            puerta.SetResult();
            return puerta;
        }

        public void Bloquear() => _puerta = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Liberar() => _puerta.SetResult();

        public void FallarLaProxima() => _fallar = true;

        public async ValueTask<IReadOnlyList<CampanaRevision>> BuscarAsync(string marca, string modelo, CancellationToken cancelacion = default)
        {
            Interlocked.Increment(ref _llamadas);
            await _puerta.Task;
            if (_fallar)
            {
                _fallar = false;
                throw new HttpRequestException("503", null, HttpStatusCode.ServiceUnavailable);
            }

            return _respuesta;
        }
    }
}
