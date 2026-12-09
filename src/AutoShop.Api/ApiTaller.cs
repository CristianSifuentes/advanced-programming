using AutoShop.Api.Diagnostico;
using AutoShop.Api.Inspecciones;
using AutoShop.Store.Canales;
using AutoShop.Api.TiempoReal;
using AutoShop.Store;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AutoShop.Api;

// Avanzado 15 · La aplicación web: servicios, endpoints HTTP (minimal APIs) y el hub de SignalR.
// Las acciones llegan por HTTP (POST); las NOTIFICACIONES salen por SignalR a quien esté conectado.
public static class ApiTaller
{
    public static WebApplication Crear(string[] args, Action<WebApplicationBuilder>? configurar = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton(_ => VehiculosDeEjemplo());
        builder.Services.AddSingleton<INotificador, NotificadorRegistro>();
        builder.Services.AddSingleton(new ColaTaller(plazasDeEspera: 5));
        builder.Services.AddSingleton(sp => new ServicioInspeccion(
            sp.GetRequiredService<RepositorioVehiculosEnMemoria>(), sp.GetRequiredService<INotificador>(), sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<ILogger<ServicioInspeccion>>()));
        builder.Services.AddSingleton<TallerEnVivo>();
        builder.Services.AddHostedService<PuenteTallerSignalR>();
        // Avanzado 19: la misma instancia es el servicio en segundo plano y la que lee el endpoint de diagnóstico.
        builder.Services.AddSingleton<SondaThreadPool>();
        builder.Services.AddHostedService(sp => sp.GetRequiredService<SondaThreadPool>());
        // Avanzado 23: la cola acotada de inspecciones y su consumidor en segundo plano.
        builder.Services.AddSingleton(new ColaInspecciones(builder.Configuration.GetValue("Inspecciones:Capacidad", 20)));
        builder.Services.AddHostedService<TrabajadorInspecciones>();
        builder.Services.AddSignalR();

        // Avanzado 17 · En desarrollo, consola legible; fuera de él, una línea JSON por log con todas sus propiedades
        // (y los ámbitos), que es lo que leen los recolectores de logs. Los niveles por categoría: appsettings.json.
        if (!builder.Environment.IsDevelopment())
        {
            builder.Logging.ClearProviders();
            builder.Logging.AddJsonConsole(opciones => opciones.IncludeScopes = true);
        }

        configurar?.Invoke(builder);   // los tests y la demo cambian aquí lo que necesiten

        WebApplication app = builder.Build();
        app.UseDefaultFiles();
        app.UseStaticFiles();   // wwwroot/index.html: la pantalla de la sala de espera
        MapearEndpoints(app);
        app.MapHub<TallerHub>(TallerHub.Ruta);
        return app;
    }

    private static void MapearEndpoints(WebApplication app)
    {
        app.MapGet("/cola", async (TallerEnVivo taller, CancellationToken cancelacion) =>
            await taller.EnExclusivaAsync((_, cola) => cola.VerCola().Select(v => $"{v.Marca} {v.Modelo}").ToArray(), cancelacion));

        // Llega un vehículo: entra en la cola. El aviso a las pantallas lo hace el evento → PuenteTallerSignalR.
        app.MapPost("/cola/{matricula}", async Task<Results<Ok<int>, NotFound<string>, Conflict<string>>> (string matricula, TallerEnVivo taller, CancellationToken cancelacion) =>
            await taller.EnExclusivaAsync<Results<Ok<int>, NotFound<string>, Conflict<string>>>((repositorio, cola) =>
                repositorio.Buscar(matricula) is not { } vehiculo
                    ? TypedResults.NotFound($"No hay ningún vehículo con matrícula {matricula}.")
                    : cola.Llegar(vehiculo).Match<int, Results<Ok<int>, NotFound<string>, Conflict<string>>>(
                        posicion => TypedResults.Ok(posicion),
                        errores => TypedResults.Conflict(errores[0])),
                cancelacion));

        app.MapPost("/cola/atender", async Task<Results<Ok<string>, NoContent>> (TallerEnVivo taller, CancellationToken cancelacion) =>
            await taller.EnExclusivaAsync<Results<Ok<string>, NoContent>>((_, cola) =>
                cola.TryAtenderSiguiente(out VehiculoMotorizado? vehiculo)
                    ? TypedResults.Ok($"{vehiculo.Marca} {vehiculo.Modelo}")
                    : TypedResults.NoContent(),
                cancelacion));

        // Avanzado 19: estado del thread pool. Mide en el momento (la sonda en segundo plano mide cada segundo y avisa
        // en los logs). Un balanceador o una alerta pueden leerlo para detectar el hambre antes que los usuarios.
        app.MapGet("/diagnostico/threadpool", async (CancellationToken cancelacion) =>
            TypedResults.Ok(await ThreadPoolDiagnostico.MedirAsync(cancelacion)));

        // Avanzado 24: CPU, hilos y memoria del proceso. Comparando dos lecturas se ve si el servidor trabaja o espera.
        app.MapGet("/diagnostico/proceso", () => TypedResults.Ok(InstantaneaProceso.Tomar()));

        // Avanzado 23 · Encolar en vez de esperar: 202 Accepted al momento; el resultado llega por SignalR.
        // Con la cola llena, 503 + Retry-After (contrapresión): mejor decir "ahora no" que acumular sin límite.
        app.MapPost("/inspecciones/{matricula}/cola", async Task<Results<Accepted<SolicitudAceptada>, NotFound<string>, StatusCodeHttpResult>> (
            string matricula, PeticionInspeccion peticion, TallerEnVivo taller, ColaInspecciones cola, TimeProvider reloj, HttpResponse respuesta, CancellationToken cancelacion) =>
        {
            if (await taller.EnExclusivaAsync((repositorio, _) => repositorio.Buscar(matricula), cancelacion) is null)
            {
                return TypedResults.NotFound($"No hay ningún vehículo con matrícula {matricula}.");
            }

            if (!cola.TryEncolar(new SolicitudInspeccion(matricula, peticion.Defectos ?? [], peticion.Email, reloj.GetUtcNow())))
            {
                respuesta.Headers.RetryAfter = "5";
                return TypedResults.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            return TypedResults.Accepted((string?)null, new SolicitudAceptada(matricula, cola.Pendientes));
        });

        app.MapPost("/inspecciones/{matricula}", async Task<Results<Ok<InspeccionDto>, NotFound<string>>> (string matricula, PeticionInspeccion peticion, TallerEnVivo taller, CancellationToken cancelacion) =>
        {
            try
            {
                InformeInspeccion informe = await taller.EnExclusivaAsync(
                    (_, _, servicio) => servicio.InspeccionarAsync(matricula, peticion.Defectos ?? [], peticion.Email, cancelacion), cancelacion);
                return TypedResults.Ok(InspeccionDto.Desde(informe));
            }
            catch (VehiculoNoEncontradoException ex)
            {
                return TypedResults.NotFound(ex.Message);
            }
        });
    }

    private static RepositorioVehiculosEnMemoria VehiculosDeEjemplo()
    {
        RepositorioVehiculosEnMemoria repositorio = new();
        repositorio.Registrar("1234 BCD", new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));
        repositorio.Registrar("5678 DFG", new Moto("Ducati", "Monster", 250m, 2, 111m, "Gasolina", 937));
        repositorio.Registrar("9012 GHJ", new Camion("Volvo", "FH16", 120m, 750m, "Diésel", 20_000m, 3));
        repositorio.Registrar("3456 KLM", new Coche("Toyota", "Corolla", 180m, 4, 122m, "Híbrido", "Delantera"));
        return repositorio;
    }

    private sealed class NotificadorRegistro(ILogger<NotificadorRegistro> registro) : INotificador
    {
        public Task EnviarAsync(string destinatario, string mensaje, CancellationToken cancelacion = default)
        {
            registro.LogInformation("Aviso a {Destinatario}: {Mensaje}", destinatario, mensaje);
            return Task.CompletedTask;
        }
    }
}

public sealed record PeticionInspeccion(string Email, IReadOnlyList<string>? Defectos);

public sealed record SolicitudAceptada(string Matricula, int Pendientes);
