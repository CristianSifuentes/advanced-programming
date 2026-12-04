using System.Diagnostics;
using System.Net;
using System.Text;
using AutoShop.Externos;
using AutoShop.Store;
using AutoShop.Store.Campanas;
using Microsoft.Extensions.DependencyInjection;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 13 · Implementar HttpClient correctamente
// https://www.netmentor.es/entrada/implementar-httpclient
//
// En el proyecto:
//   Store/Campanas                       ICatalogoCampanas (lo que el dominio necesita) y ServicioCampanas
//   AutoShop.Externos                    proyecto nuevo: la implementación por HTTP
//     ClienteCampanasHttp                cliente TIPADO: recibe el HttpClient, escapa la URL, 404 → vacío, JSON con
//                                        generación de código
//     ServiciosExternos                  AddHttpClient<,> + AddStandardResilienceHandler en un solo sitio
//   ManejadorHttpFalso (tests)           probar el cliente sin red ni servidor
//
// Aquí no hay un servidor de campañas de verdad: el último eslabón de la cadena de manejadores se sustituye por
// uno simulado (el mismo truco que usan los tests). Todo lo demás es la configuración real.
//
// Matices respecto al artículo:
//   - Los reintentos ya no se escriben a mano con Polly: Microsoft.Extensions.Http.Resilience trae una
//     configuración estándar razonable (y se puede ajustar). Solo se reintentan errores transitorios.
//   - Reintentar solo es seguro si la operación es IDEMPOTENTE (un GET). Reintentar un POST que crea algo puede
//     crearlo dos veces: para eso, claves de idempotencia en la API.
// ============================================================================
public static class Avanzado13HttpClient
{
    private static readonly Uri Base = new("https://campanas.example.com/v1");

    public static async Task EjecutarAsync()
    {
        await Paso1ElClienteTipadoYLosReintentos();
        await Paso2ElCasoDeUso();
        Paso3PorQueNoNewHttpClient();
    }

    private static ServiceProvider Montar(ServidorSimulado servidor)
    {
        ServiceCollection servicios = new();
        servicios.AddTransient<RegistroPeticiones>();
        servicios.AddCatalogoCampanas(Base, opciones => opciones.Retry.Delay = TimeSpan.FromMilliseconds(200))
            .AddHttpMessageHandler<RegistroPeticiones>()          // DESPUÉS de la resiliencia: ve cada intento
            .ConfigurePrimaryHttpMessageHandler(() => servidor);  // el que "envía": aquí, el servidor simulado
        return servicios.BuildServiceProvider();
    }

    private static async Task Paso1ElClienteTipadoYLosReintentos()
    {
        Console.WriteLine("\n--- Paso 1: el cliente tipado y los reintentos ---");
        using ServiceProvider contenedor = Montar(new ServidorSimulado(fallosIniciales: 2));
        ICatalogoCampanas catalogo = contenedor.GetRequiredService<ICatalogoCampanas>();

        long inicio = Stopwatch.GetTimestamp();
        IReadOnlyList<CampanaRevision> campanas = await catalogo.BuscarAsync("Seat", "León");
        Console.WriteLine($"Respuesta tras {Stopwatch.GetElapsedTime(inicio).TotalMilliseconds:F0} ms (esperas exponenciales con jitter entre intentos):");
        foreach (CampanaRevision campana in campanas)
        {
            Console.WriteLine($"  {campana.Codigo} · {campana.Descripcion} (desde {campana.Desde:dd/MM/yyyy})");
        }

        Console.WriteLine($"Modelo sin campañas (404): {(await catalogo.BuscarAsync("Seat", "Ibiza")).Count} campañas");
    }

    private static async Task Paso2ElCasoDeUso()
    {
        Console.WriteLine("\n--- Paso 2: el dominio usa la interfaz, no HTTP ---");
        using ServiceProvider contenedor = Montar(new ServidorSimulado(fallosIniciales: 0));
        ServicioCampanas servicio = new(contenedor.GetRequiredService<ICatalogoCampanas>(), new NotificadorConsola());
        Coche coche = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera") { Propietario = new Cliente("12345678Z", "Ana", "ana@example.com") };

        await servicio.RevisarAsync(coche);
    }

    private static void Paso3PorQueNoNewHttpClient()
    {
        Console.WriteLine("\n--- Paso 3: por qué no 'new HttpClient()' en cada petición ---");
        Console.WriteLine("using HttpClient c = new(); → cada uno abre sus conexiones; al cerrarlas, el sistema las deja en TIME_WAIT");
        Console.WriteLine("  (unos minutos). Con mucho tráfico se agotan los puertos: SocketException aunque el servidor esté bien.");
        Console.WriteLine("static HttpClient para siempre → reutiliza conexiones, pero no se entera si la IP del servicio cambia (DNS).");
        Console.WriteLine("IHttpClientFactory → HttpClient nuevos y baratos sobre manejadores compartidos que se reciclan cada 2 min.");
        Console.WriteLine("(Sin inyección de dependencias: un static HttpClient con SocketsHttpHandler { PooledConnectionLifetime }.)");
    }

    // Un DelegatingHandler es un eslabón de la cadena: recibe la petición, puede hacer algo, y la pasa al siguiente.
    private sealed class RegistroPeticiones : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken cancelacion)
        {
            HttpResponseMessage respuesta = await base.SendAsync(peticion, cancelacion);
            Console.WriteLine($"  → {peticion.Method} {peticion.RequestUri?.PathAndQuery} · {(int)respuesta.StatusCode} {respuesta.StatusCode}");
            return respuesta;
        }
    }

    // El "servidor": falla las primeras peticiones con 503 y después responde.
    private sealed class ServidorSimulado(int fallosIniciales) : HttpMessageHandler
    {
        private int _peticiones;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken cancelacion)
        {
            if (Interlocked.Increment(ref _peticiones) <= fallosIniciales)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            }

            if (peticion.RequestUri?.Query.Contains("modelo=Le%C3%B3n", StringComparison.Ordinal) != true)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            }

            const string Json = """
                [ { "codigo": "R-2026-01", "marca": "Seat", "modelo": "León", "descripcion": "Bomba de agua", "desde": "2026-01-15" },
                  { "codigo": "R-2026-07", "marca": "Seat", "modelo": "León", "descripcion": "Airbag del copiloto", "desde": "2026-03-02" } ]
                """;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Json, Encoding.UTF8, "application/json") });
        }
    }

    private sealed class NotificadorConsola : INotificador
    {
        public Task EnviarAsync(string destinatario, string mensaje, CancellationToken cancelacion = default)
        {
            Console.WriteLine($"  [aviso a {destinatario}] {mensaje}");
            return Task.CompletedTask;
        }
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 13)
// ============================================================================

// --- 1 · CS0029: Timeout es un TimeSpan, no "segundos" ---
// HttpClient http = new(); http.Timeout = 5;          // → http.Timeout = TimeSpan.FromSeconds(5);
// (Con la resiliencia estándar, los timeouts por intento y total los pone ella; HttpClient.Timeout es el último tope.)

// --- 2 · En ejecución: BaseAddress sin barra final + ruta relativa → se pierde el último segmento ---
// BaseAddress = "https://api/v1" y GetAsync("campanas") → https://api/campanas. AddCatalogoCampanas añade la barra.

// --- 3 · En ejecución: InvalidOperationException al cambiar BaseAddress o Timeout después de la primera petición ---
// Se configuran al crear el cliente (en AddHttpClient), no en cada llamada.
