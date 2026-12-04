using AutoShop.Store.Campanas;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

namespace AutoShop.Externos;

// Avanzado 13 · Registro del cliente en el contenedor de dependencias, en UN sitio.
//
// AddHttpClient<ICatalogoCampanas, ClienteCampanasHttp> registra un CLIENTE TIPADO: cada vez que alguien pide un
// ICatalogoCampanas recibe un ClienteCampanasHttp nuevo (transitorio) con un HttpClient de la factoría. Los
// HttpClient son baratos; lo caro (el manejador con sus conexiones) lo reutiliza la factoría y lo recicla cada
// 2 minutos (HandlerLifetime) para notar cambios de DNS.
//
// AddStandardResilienceHandler (Microsoft.Extensions.Http.Resilience, construido sobre Polly v8) añade, de fuera
// hacia dentro: límite de peticiones simultáneas, timeout TOTAL, reintentos con espera exponencial y jitter
// (solo para errores transitorios: 408, 429, 5xx y fallos de red; nunca un 400 o un 404), circuit breaker y
// timeout POR INTENTO. Antes esto eran ~40 líneas de políticas de Polly escritas a mano.
public static class ServiciosExternos
{
    public static IHttpClientBuilder AddCatalogoCampanas(
        this IServiceCollection servicios,
        Uri direccionBase,
        Action<HttpStandardResilienceOptions>? configurarResiliencia = null)
    {
        ArgumentNullException.ThrowIfNull(servicios);
        ArgumentNullException.ThrowIfNull(direccionBase);

        IHttpClientBuilder cliente = servicios.AddHttpClient<ICatalogoCampanas, ClienteCampanasHttp>(http =>
        {
            // La barra final importa: con "https://api/v1" y la ruta relativa "campanas", la URL sería
            // "https://api/campanas" (se sustituye el último segmento), no "https://api/v1/campanas".
            http.BaseAddress = direccionBase.AbsoluteUri.EndsWith('/') ? direccionBase : new Uri(direccionBase.AbsoluteUri + "/");
            http.DefaultRequestHeaders.UserAgent.ParseAdd("AutoShop/1.0");
        });

        cliente.AddStandardResilienceHandler(opciones => configurarResiliencia?.Invoke(opciones));
        return cliente;
    }
}
