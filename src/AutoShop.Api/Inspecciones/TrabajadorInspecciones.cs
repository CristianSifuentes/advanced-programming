using AutoShop.Store.Canales;

namespace AutoShop.Api.Inspecciones;

// Avanzado 23 · El CONSUMIDOR de la API: un BackgroundService que saca solicitudes de ColaInspecciones y las
// inspecciona. El aviso a las pantallas sale solo: ServicioInspeccion lanza InspeccionCompletada y
// PuenteTallerSignalR (lección 15) lo envía por SignalR.
//
// Un solo trabajador: el repositorio en memoria y la cola del taller se usan en exclusiva (TallerEnVivo), así que
// más trabajadores solo esperarían su turno. Con MySQL se podrían subir (ProcesadorInspecciones admite N).
//
// Apagado ordenado: al parar la aplicación se CIERRA la cola (la API deja de aceptar) y el trabajador termina lo
// que ya estaba dentro, hasta donde dé el tiempo de apagado del host (30 s por defecto en .NET 11).
public sealed partial class TrabajadorInspecciones(ColaInspecciones cola, TallerEnVivo taller, ILogger<TrabajadorInspecciones> registro) : BackgroundService
{
    public const int Trabajadores = 1;

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        // Sin stoppingToken a propósito: la cola se vacía al cerrarla (StopAsync), no se abandona a medias.
        ProcesadorInspecciones.ProcesarAsync(cola, Trabajadores, ProcesarAsync, (solicitud, ex) => Fallo(registro, ex, solicitud.Matricula));

    // La misma inspección que hacía el endpoint síncrono, ahora fuera de la petición.
    private Task ProcesarAsync(SolicitudInspeccion solicitud, CancellationToken cancelacion) =>
        taller.EnExclusivaAsync(
            (_, _, servicio) => servicio.InspeccionarAsync(solicitud.Matricula, solicitud.Defectos, solicitud.Email, cancelacion),
            cancelacion);

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        cola.Cerrar();
        await base.StopAsync(cancellationToken);
    }

    [LoggerMessage(EventId = 1201, Level = LogLevel.Error, Message = "La inspección encolada de {Matricula} falló")]
    private static partial void Fallo(ILogger registro, Exception error, string matricula);
}
