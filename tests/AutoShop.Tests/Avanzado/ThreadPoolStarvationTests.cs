using System.Net.Http.Json;
using System.Text.Json;
using AutoShop.Api;
using AutoShop.Api.Diagnostico;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace AutoShop.Tests.Avanzado;

// Avanzado 19 · Provocar hambre de verdad en un test lo haría lento e inestable (depende de las CPU de la máquina y de
// los demás tests en paralelo; eso lo enseña la demo). Aquí se prueba lo que DECIDE: la clasificación, el aviso de
// la sonda con una medición controlada y el endpoint de la API.
public class ThreadPoolStarvationTests
{
    [Theory]
    [InlineData(0, EstadoThreadPool.Sano)]
    [InlineData(49, EstadoThreadPool.Sano)]
    [InlineData(50, EstadoThreadPool.Lento)]
    [InlineData(499, EstadoThreadPool.Lento)]
    [InlineData(500, EstadoThreadPool.Hambriento)]
    [InlineData(5_000, EstadoThreadPool.Hambriento)]
    public void Clasificar_PorLaEsperaParaEmpezar(int milisegundos, EstadoThreadPool esperado) =>
        Assert.Equal(esperado, ThreadPoolDiagnostico.Clasificar(TimeSpan.FromMilliseconds(milisegundos)));

    [Fact]
    public async Task LasDosMediciones_UsanElPoolReal()
    {
        MedicionThreadPool asincrona = await ThreadPoolDiagnostico.MedirAsync();
        MedicionThreadPool bloqueando = await Task.Factory.StartNew(() => ThreadPoolDiagnostico.MedirBloqueando(), TaskCreationOptions.LongRunning);

        Assert.All([asincrona, bloqueando], m =>
        {
            Assert.InRange(m.Espera, TimeSpan.Zero, TimeSpan.FromSeconds(10));
            Assert.True(m.Hilos > 0);
            Assert.Equal(ThreadPoolDiagnostico.Clasificar(m.Espera), m.Estado);
        });
    }

    [Fact]
    public void Sonda_ConElPoolHambriento_AvisaConElEvento1101()
    {
        FakeLogger<SondaThreadPool> registro = new();
        MedicionThreadPool hambre = new(TimeSpan.FromMilliseconds(800), Hilos: 40, Pendientes: 300, EstadoThreadPool.Hambriento);
        using SondaThreadPool sonda = new(registro, _ => hambre);

        sonda.Comprobar();

        FakeLogRecord aviso = Assert.Single(registro.Collector.GetSnapshot());
        Assert.Equal(LogLevel.Warning, aviso.Level);
        Assert.Equal(1101, aviso.Id.Id);
        Assert.Equal("Hambriento", aviso.GetStructuredStateValue("Estado"));
        Assert.Equal("300", aviso.GetStructuredStateValue("Pendientes"));
        Assert.Same(hambre, sonda.Ultima);
    }

    [Fact]
    public void Sonda_ConElPoolSano_NoRegistraNada()
    {
        FakeLogger<SondaThreadPool> registro = new();
        using SondaThreadPool sonda = new(registro, _ => new(TimeSpan.FromMilliseconds(1), 8, 0, EstadoThreadPool.Sano));

        sonda.Comprobar();

        Assert.Empty(registro.Collector.GetSnapshot());
        Assert.Equal(EstadoThreadPool.Sano, sonda.Ultima?.Estado);
    }

    [Fact]
    public async Task Api_DiagnosticoThreadPool_DevuelveElEstadoComoTexto()
    {
        await using WebApplicationFactory<TallerEnVivo> fabrica = new();

        JsonElement json = await fabrica.CreateClient().GetFromJsonAsync<JsonElement>("/diagnostico/threadpool");

        Assert.Contains(json.GetProperty("estado").GetString(), Enum.GetNames<EstadoThreadPool>());
        Assert.True(json.GetProperty("hilos").GetInt32() > 0);
    }
}
