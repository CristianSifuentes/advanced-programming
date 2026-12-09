using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AutoShop.IntegrationTests.Despliegue;

// Avanzado 21 · Pocas pruebas, rápidas, que responden "¿el despliegue funciona?". Reglas, porque pueden ejecutarse
// contra un entorno COMPARTIDO:
//   - Solo lectura o sin efectos: nada de inspeccionar vehículos reales ni de vaciar la cola de nadie.
//   - Nada que dependa de datos concretos del entorno salvo lo que el propio despliegue garantiza.
//   - Que el fallo diga qué está mal (qué ruta, qué código), no solo "falló".
[Trait("Categoria", "Humo")]
public sealed class PruebasHumoApiTests(ApiObjetivo api) : IClassFixture<ApiObjetivo>
{
    [Fact]
    public async Task LaPantallaDeLaSalaDeEspera_SeSirve()
    {
        // Un clásico de despliegue: wwwroot no se publicó. En memoria nunca falla; desplegado, sí puede.
        HttpResponseMessage respuesta = await api.Cliente.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("text/html", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.Contains("signalr", await respuesta.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LaCola_Responde()
    {
        string[]? cola = await api.Cliente.GetFromJsonAsync<string[]>("/cola");

        Assert.NotNull(cola);
    }

    [Fact]
    public async Task ElThreadPool_NoEstaHambriento()
    {
        JsonElement estado = await api.Cliente.GetFromJsonAsync<JsonElement>("/diagnostico/threadpool");

        Assert.NotEqual("Hambriento", estado.GetProperty("estado").GetString());
    }

    [Fact]
    public async Task UnaMatriculaInexistente_Da404YNoToca()
    {
        // Sin efectos: el vehículo no existe, así que no se inspecciona ni se avisa a nadie.
        HttpResponseMessage respuesta = await api.Cliente.PostAsJsonAsync("/inspecciones/0000-ZZZ", new { Email = "humo@example.com" });

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task ElHubDeSignalR_AceptaLaNegociacion()
    {
        HttpResponseMessage respuesta = await api.Cliente.PostAsync("/hubs/taller/negotiate?negotiateVersion=1", null);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }
}
