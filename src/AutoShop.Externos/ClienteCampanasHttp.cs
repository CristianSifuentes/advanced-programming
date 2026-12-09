using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AutoShop.Store.Campanas;

namespace AutoShop.Externos;

// ============================================================================
// Avanzado 13 · Un cliente HTTP TIPADO.
// https://www.netmentor.es/entrada/implementar-httpclient
//
// La clase recibe un HttpClient por el constructor y NO lo crea ni lo libera: se lo da IHttpClientFactory
// (ver ServiciosExternos.AddCatalogoCampanas), que ya le ha puesto la dirección base, el timeout y los reintentos.
//
//   GET {base}/campanas?marca=Seat&modelo=Le%C3%B3n
//   200 → [ { "codigo": "...", "marca": "...", "modelo": "...", "descripcion": "...", "desde": "2026-01-15" } ]
//   404 → el fabricante no está en el catálogo: para nosotros, "sin campañas"
//   otro error → HttpRequestException con el StatusCode (después de que los reintentos se rindan)
//
// Matices respecto al artículo:
//   - Nunca 'using HttpClient cliente = new()' por petición: cada uno abre sus propios sockets, que al cerrarse
//     quedan un rato en TIME_WAIT; con mucho tráfico se agotan los puertos. Y un HttpClient estático para siempre
//     no se entera de cambios de DNS. IHttpClientFactory resuelve las dos cosas reciclando los manejadores.
//   - Los valores de la URL se escapan (Uri.EscapeDataString): "Clase C" o "León" no pueden ir tal cual.
//   - JSON con System.Text.Json y GENERACIÓN DE CÓDIGO (JsonSerializerContext): sin reflexión al ejecutar,
//     más rápido al arrancar y compatible con Native AOT (lección 18).
// ============================================================================
public sealed class ClienteCampanasHttp(HttpClient http) : ICatalogoCampanas
{
    private readonly HttpClient _http = http ?? throw new ArgumentNullException(nameof(http));

    // Avanzado 22 · 'async ValueTask<T>': el compilador genera la misma máquina de estados que con Task.
    public async ValueTask<IReadOnlyList<CampanaRevision>> BuscarAsync(string marca, string modelo, CancellationToken cancelacion = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(marca);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelo);

        string ruta = $"campanas?marca={Uri.EscapeDataString(marca)}&modelo={Uri.EscapeDataString(modelo)}";

        // ResponseHeadersRead: devuelve en cuanto llegan las cabeceras y el cuerpo se lee como stream,
        // sin copiarlo entero a un búfer antes de deserializar.
        using HttpResponseMessage respuesta = await _http.GetAsync(ruta, HttpCompletionOption.ResponseHeadersRead, cancelacion);

        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            return [];
        }

        respuesta.EnsureSuccessStatusCode();   // HttpRequestException con StatusCode si no es 2xx

        CampanaRevision[]? campanas = await respuesta.Content.ReadFromJsonAsync(JsonCampanas.Default.CampanaRevisionArray, cancelacion);
        return campanas ?? [];
    }
}

// El generador de System.Text.Json escribe en compilación el código que (de)serializa estos tipos.
// Web: nombres en camelCase y sin distinguir mayúsculas al leer, como las API REST habituales.
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(CampanaRevision[]))]
public sealed partial class JsonCampanas : JsonSerializerContext;
