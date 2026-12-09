using System.Net;
using AutoShop.Externos;
using AutoShop.Store;
using AutoShop.Store.Campanas;
using AutoShop.Tests.Dobles;
using Microsoft.Extensions.DependencyInjection;

namespace AutoShop.Tests.Avanzado;

// Avanzado 13 · El cliente tipado con un manejador falso (sin red) y el registro completo con IHttpClientFactory.
public class HttpClientTests
{
    private static readonly Uri Base = new("https://campanas.example.com/v1");

    private const string DosCampanas = """
        [
          { "codigo": "R-2026-01", "marca": "Seat", "modelo": "León", "descripcion": "Bomba de agua", "desde": "2026-01-15" },
          { "codigo": "R-2026-07", "marca": "Seat", "modelo": "León", "descripcion": "Airbag del copiloto", "desde": "2026-03-02" }
        ]
        """;

    private static ClienteCampanasHttp Cliente(ManejadorHttpFalso manejador) =>
        new(new HttpClient(manejador) { BaseAddress = new Uri(Base.AbsoluteUri + "/") });

    [Fact]
    public async Task Buscar_EscapaLosValoresDeLaUrlYLeeElJson()
    {
        ManejadorHttpFalso manejador = new(() => ManejadorHttpFalso.Json(DosCampanas));

        IReadOnlyList<CampanaRevision> campanas = await Cliente(manejador).BuscarAsync("Mercedes-Benz", "Clase C León");

        Assert.Equal("https://campanas.example.com/v1/campanas?marca=Mercedes-Benz&modelo=Clase%20C%20Le%C3%B3n",
            manejador.Peticiones.Single().RequestUri!.AbsoluteUri);
        Assert.Equal(2, campanas.Count);
        Assert.Equal(new CampanaRevision("R-2026-01", "Seat", "León", "Bomba de agua", new DateOnly(2026, 1, 15)), campanas[0]);
    }

    [Fact]
    public async Task Buscar_Con404_DevuelveListaVacia()
    {
        ManejadorHttpFalso manejador = new(() => ManejadorHttpFalso.Estado(HttpStatusCode.NotFound));

        Assert.Empty(await Cliente(manejador).BuscarAsync("Seat", "León"));
    }

    [Fact]
    public async Task Buscar_ConErrorDelServidor_LanzaConElCodigo()
    {
        ManejadorHttpFalso manejador = new(() => ManejadorHttpFalso.Estado(HttpStatusCode.InternalServerError));

        HttpRequestException error = await Assert.ThrowsAsync<HttpRequestException>(() => Cliente(manejador).BuscarAsync("Seat", "León").AsTask());

        Assert.Equal(HttpStatusCode.InternalServerError, error.StatusCode);
    }

    [Fact]
    public async Task Buscar_ConTokenCancelado_NoEnviaNada()
    {
        ManejadorHttpFalso manejador = new(() => ManejadorHttpFalso.Json("[]"));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Cliente(manejador).BuscarAsync("Seat", "León", new CancellationToken(canceled: true)).AsTask());
        Assert.Empty(manejador.Peticiones);
    }

    [Theory]
    [InlineData("", "León")]
    [InlineData("Seat", " ")]
    public async Task Buscar_ValidaLosArgumentos(string marca, string modelo) =>
        await Assert.ThrowsAsync<ArgumentException>(() => Cliente(new ManejadorHttpFalso()).BuscarAsync(marca, modelo).AsTask());

    // --- El registro real: IHttpClientFactory + resiliencia, cambiando solo el manejador del final ---

    private static ServiceProvider Contenedor(ManejadorHttpFalso manejador)
    {
        ServiceCollection servicios = new();
        servicios.AddCatalogoCampanas(Base, opciones =>
            {
                opciones.Retry.Delay = TimeSpan.FromMilliseconds(1);   // en tests no se espera de verdad
                opciones.Retry.UseJitter = false;
            })
            .ConfigurePrimaryHttpMessageHandler(() => manejador);
        return servicios.BuildServiceProvider();
    }

    [Fact]
    public async Task Factoria_ReintentaLosErroresTransitorios()
    {
        ManejadorHttpFalso manejador = new(
            () => ManejadorHttpFalso.Estado(HttpStatusCode.ServiceUnavailable),
            () => ManejadorHttpFalso.Estado(HttpStatusCode.ServiceUnavailable),
            () => ManejadorHttpFalso.Json(DosCampanas));
        using ServiceProvider contenedor = Contenedor(manejador);

        IReadOnlyList<CampanaRevision> campanas = await contenedor.GetRequiredService<ICatalogoCampanas>().BuscarAsync("Seat", "León");

        Assert.Equal(2, campanas.Count);
        Assert.Equal(3, manejador.Peticiones.Count);   // dos 503 reintentados y el 200
    }

    [Fact]
    public async Task Factoria_NoReintentaUnErrorDelCliente()
    {
        ManejadorHttpFalso manejador = new(() => ManejadorHttpFalso.Estado(HttpStatusCode.BadRequest));
        using ServiceProvider contenedor = Contenedor(manejador);

        await Assert.ThrowsAsync<HttpRequestException>(() => contenedor.GetRequiredService<ICatalogoCampanas>().BuscarAsync("Seat", "León").AsTask());
        Assert.Single(manejador.Peticiones);   // un 400 no se arregla repitiendo
    }

    [Fact]
    public async Task Factoria_PoneLaDireccionBaseConBarraYElUserAgent()
    {
        ManejadorHttpFalso manejador = new(() => ManejadorHttpFalso.Json("[]"));
        using ServiceProvider contenedor = Contenedor(manejador);

        await contenedor.GetRequiredService<ICatalogoCampanas>().BuscarAsync("Seat", "León");

        HttpRequestMessage peticion = manejador.Peticiones.Single();
        Assert.StartsWith("https://campanas.example.com/v1/campanas?", peticion.RequestUri!.AbsoluteUri);   // sin la barra se perdería "v1"
        Assert.Contains("AutoShop/1.0", peticion.Headers.UserAgent.ToString(), StringComparison.Ordinal);
    }

    // --- El caso de uso del dominio, con el catálogo falso ---

    [Fact]
    public async Task ServicioCampanas_AvisaAlPropietarioSoloSiHayCampanas()
    {
        NotificadorEspia notificador = new();
        Coche conCampana = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera") { Propietario = new Cliente("12345678Z", "Ana", "ana@example.com") };
        Coche sinCampana = new("Seat", "Ibiza", 190m, 4, 95m, "Gasolina", "Delantera") { Propietario = new Cliente("87654321X", "Luis", "luis@example.com") };
        ServicioCampanas servicio = new(new CatalogoFalso(), notificador);

        Assert.Single(await servicio.RevisarAsync(conCampana));
        Assert.Empty(await servicio.RevisarAsync(sinCampana));

        (string destinatario, string mensaje) = Assert.Single(notificador.Enviados);
        Assert.Equal("ana@example.com", destinatario);
        Assert.Contains("R-1", mensaje, StringComparison.Ordinal);
    }

    private sealed class CatalogoFalso : ICatalogoCampanas
    {
        public ValueTask<IReadOnlyList<CampanaRevision>> BuscarAsync(string marca, string modelo, CancellationToken cancelacion = default) =>
            ValueTask.FromResult<IReadOnlyList<CampanaRevision>>(modelo == "León" ? [new("R-1", marca, modelo, "Bomba de agua", new DateOnly(2026, 1, 1))] : []);
    }
}
