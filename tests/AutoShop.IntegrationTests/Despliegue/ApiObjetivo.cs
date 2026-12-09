using AutoShop.Api;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AutoShop.IntegrationTests.Despliegue;

// ============================================================================
// Avanzado 21 · Pruebas de humo: las MISMAS pruebas contra la API en memoria o contra un entorno desplegado.
// https://www.netmentor.es/entrada/utilidad-test-integracion
//
//   dotnet test --filter Categoria=Humo                                       → la API arrancada en memoria
//   AUTOSHOP_API_URL=https://autoshop-dev.example.com dotnet test --filter Categoria=Humo
//                                                                              → el entorno desplegado de verdad
//
// El artículo describe dos maneras de probar un entorno: un proyecto aparte que se lanza contra dev/QA tras
// desplegar, o pruebas en el pipeline contra el despliegue nuevo ANTES de pasarle tráfico (blue/green). Con un
// objetivo configurable, estas pruebas sirven para las dos: en CI se ejecutan en memoria con cada cambio (así no se
// quedan desfasadas respecto al código) y el pipeline las vuelve a lanzar contra el entorno recién desplegado.
//
// En memoria se prueba el CÓDIGO; contra el entorno se prueba el DESPLIEGUE: configuración, permisos, red,
// certificados, ficheros estáticos que no se copiaron... lo que en memoria siempre está bien.
// ============================================================================
public sealed class ApiObjetivo : IAsyncLifetime
{
    public const string VariableUrl = "AUTOSHOP_API_URL";

    private WebApplicationFactory<TallerEnVivo>? _enMemoria;

    public HttpClient Cliente { get; private set; } = null!;

    public bool EsEntornoDesplegado { get; private set; }

    public Task InitializeAsync()
    {
        string? url = Environment.GetEnvironmentVariable(VariableUrl);
        if (Uri.TryCreate(url, UriKind.Absolute, out Uri? direccion))
        {
            EsEntornoDesplegado = true;
            Cliente = new HttpClient { BaseAddress = direccion, Timeout = TimeSpan.FromSeconds(15) };
        }
        else
        {
            _enMemoria = new WebApplicationFactory<TallerEnVivo>();
            Cliente = _enMemoria.CreateClient();
        }

        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        Cliente.Dispose();
        if (_enMemoria is not null)
        {
            await _enMemoria.DisposeAsync();
        }
    }
}
