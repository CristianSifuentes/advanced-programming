using System.Net;
using System.Net.Http.Json;
using System.Threading.Channels;
using AutoShop.Api;
using AutoShop.Api.Inspecciones;
using AutoShop.Store;
using AutoShop.Store.Canales;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace AutoShop.Tests.Avanzado;

// Avanzado 23 · La cola acotada (contrapresión, cierre), los consumidores (reparto, concurrencia, fallos) y la API
// que encola en vez de esperar.
public class ChannelsTests
{
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(10);

    private static SolicitudInspeccion Solicitud(string matricula = "1234 BCD") =>
        new(matricula, [], "ana@example.com", DateTimeOffset.UnixEpoch);

    [Fact]
    public void Llena_TryEncolarDiceQueNoSinPerderNada()
    {
        ColaInspecciones cola = new(capacidad: 2);

        Assert.True(cola.TryEncolar(Solicitud("1")));
        Assert.True(cola.TryEncolar(Solicitud("2")));
        Assert.False(cola.TryEncolar(Solicitud("3")));
        Assert.Equal(2, cola.Pendientes);
    }

    [Fact]
    public async Task Llena_EncolarAsyncEsperaHastaQueUnConsumidorSaque()
    {
        ColaInspecciones cola = new(capacidad: 1);
        await cola.EncolarAsync(Solicitud("1"));

        ValueTask segunda = cola.EncolarAsync(Solicitud("2"));
        Assert.False(segunda.IsCompleted);   // contrapresión: el productor espera

        await using IAsyncEnumerator<SolicitudInspeccion> lector = cola.LeerTodasAsync().GetAsyncEnumerator();
        Assert.True(await lector.MoveNextAsync());
        await segunda.AsTask().WaitAsync(Espera);   // al sacar una, hay hueco
        Assert.Equal(1, cola.Pendientes);
    }

    [Fact]
    public async Task Cerrada_NoAceptaMasPeroTerminaLoPendiente()
    {
        ColaInspecciones cola = new(capacidad: 10);
        cola.TryEncolar(Solicitud("1"));
        cola.TryEncolar(Solicitud("2"));
        cola.Cerrar();

        Assert.False(cola.TryEncolar(Solicitud("3")));
        await Assert.ThrowsAsync<ChannelClosedException>(() => cola.EncolarAsync(Solicitud("4")).AsTask());

        List<string> procesadas = [];
        await ProcesadorInspecciones.ProcesarAsync(cola, 1, (s, _) => { procesadas.Add(s.Matricula); return Task.CompletedTask; }).WaitAsync(Espera);

        Assert.Equal(["1", "2"], procesadas);
        Assert.True(cola.Terminada.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task VariosTrabajadores_CadaSolicitudLaProcesaUnoYNuncaMasDeNALaVez()
    {
        ColaInspecciones cola = new(capacidad: 100);
        for (int i = 0; i < 30; i++)
        {
            cola.TryEncolar(Solicitud(i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        cola.Cerrar();
        System.Collections.Concurrent.ConcurrentBag<string> procesadas = [];
        int enCurso = 0;
        int maximo = 0;

        await ProcesadorInspecciones.ProcesarAsync(cola, trabajadores: 3, async (s, _) =>
        {
            int ahora = Interlocked.Increment(ref enCurso);
            InterlockedMax(ref maximo, ahora);
            await Task.Delay(5);
            procesadas.Add(s.Matricula);
            Interlocked.Decrement(ref enCurso);
        }).WaitAsync(Espera);

        Assert.Equal(30, procesadas.Distinct().Count());
        Assert.Equal(30, procesadas.Count);
        Assert.InRange(maximo, 1, 3);
    }

    private static void InterlockedMax(ref int destino, int valor)
    {
        int actual;
        while (valor > (actual = Volatile.Read(ref destino)) && Interlocked.CompareExchange(ref destino, valor, actual) != actual)
        {
        }
    }

    [Fact]
    public async Task UnFallo_NoParaAlTrabajador()
    {
        ColaInspecciones cola = new(capacidad: 10);
        foreach (string matricula in (string[])["1", "roto", "3"])
        {
            cola.TryEncolar(Solicitud(matricula));
        }

        cola.Cerrar();
        List<string> procesadas = [];
        List<(string, Exception)> fallos = [];

        await ProcesadorInspecciones.ProcesarAsync(
            cola, 1,
            (s, _) => s.Matricula == "roto" ? throw new InvalidOperationException("motor encendido") : Task.Run(() => procesadas.Add(s.Matricula)),
            (s, ex) => fallos.Add((s.Matricula, ex))).WaitAsync(Espera);

        Assert.Equal(["1", "3"], procesadas);
        (string matriculaFallida, Exception error) = Assert.Single(fallos);
        Assert.Equal("roto", matriculaFallida);
        Assert.IsType<InvalidOperationException>(error);
    }

    [Fact]
    public async Task Api_EncolaResponde202YLaInspeccionSeHaceEnSegundoPlano()
    {
        await using WebApplicationFactory<TallerEnVivo> fabrica = new();
        HttpClient http = fabrica.CreateClient();
        TaskCompletionSource<InformeInspeccion> terminada = new(TaskCreationOptions.RunContinuationsAsynchronously);
        fabrica.Services.GetRequiredService<ServicioInspeccion>().InspeccionCompletada += (_, e) => terminada.TrySetResult(e.Informe);

        HttpResponseMessage respuesta = await http.PostAsJsonAsync("/inspecciones/1234-bcd/cola", new PeticionInspeccion("ana@example.com", ["Frenos"]));

        Assert.Equal(HttpStatusCode.Accepted, respuesta.StatusCode);
        InformeInspeccion informe = await terminada.Task.WaitAsync(Espera);
        Assert.Equal("1234 BCD", informe.Matricula);
        Assert.Equal(["Frenos"], informe.Defectos);
    }

    [Fact]
    public async Task Api_MatriculaDesconocida_404SinEncolar()
    {
        await using WebApplicationFactory<TallerEnVivo> fabrica = new();

        HttpResponseMessage respuesta = await fabrica.CreateClient().PostAsJsonAsync("/inspecciones/0000-zzz/cola", new PeticionInspeccion("ana@example.com", []));

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal(0, fabrica.Services.GetRequiredService<ColaInspecciones>().Pendientes);
    }

    [Fact]
    public async Task Api_ColaLlena_503ConRetryAfter()
    {
        // Sin consumidor y con una sola plaza: la segunda solicitud ya no cabe.
        await using WebApplicationFactory<TallerEnVivo> fabrica = new WebApplicationFactory<TallerEnVivo>().WithWebHostBuilder(web =>
            web.ConfigureTestServices(servicios =>
            {
                servicios.AddSingleton(new ColaInspecciones(capacidad: 1));
                servicios.Remove(servicios.Single(d => d.ImplementationType == typeof(TrabajadorInspecciones)));
            }));
        HttpClient http = fabrica.CreateClient();
        PeticionInspeccion peticion = new("ana@example.com", []);

        Assert.Equal(HttpStatusCode.Accepted, (await http.PostAsJsonAsync("/inspecciones/1234-bcd/cola", peticion)).StatusCode);
        HttpResponseMessage llena = await http.PostAsJsonAsync("/inspecciones/5678-dfg/cola", peticion);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, llena.StatusCode);
        Assert.Equal(TimeSpan.FromSeconds(5), llena.Headers.RetryAfter?.Delta);
    }
}
