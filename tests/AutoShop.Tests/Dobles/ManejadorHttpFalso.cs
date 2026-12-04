using System.Net;
using System.Text;

namespace AutoShop.Tests.Dobles;

// Avanzado 13 · Para probar un cliente HTTP no hace falta un servidor: HttpClient delega TODO el envío en un
// HttpMessageHandler. Este falso guarda las peticiones que recibe y responde lo que se le haya preparado,
// en orden (la última respuesta se repite si se piden más).
internal sealed class ManejadorHttpFalso(params Func<HttpResponseMessage>[] respuestas) : HttpMessageHandler
{
    private readonly List<HttpRequestMessage> _peticiones = [];

    public IReadOnlyList<HttpRequestMessage> Peticiones => _peticiones;

    public static HttpResponseMessage Json(string json, HttpStatusCode estado = HttpStatusCode.OK) =>
        new(estado) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    public static HttpResponseMessage Estado(HttpStatusCode estado) => new(estado);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken cancelacion)
    {
        cancelacion.ThrowIfCancellationRequested();
        _peticiones.Add(peticion);
        return Task.FromResult(respuestas[Math.Min(_peticiones.Count, respuestas.Length) - 1]());
    }
}
