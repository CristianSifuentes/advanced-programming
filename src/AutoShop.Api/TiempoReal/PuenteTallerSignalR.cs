using AutoShop.Store;
using AutoShop.Store.Eventos;
using Microsoft.AspNetCore.SignalR;

namespace AutoShop.Api.TiempoReal;

// ============================================================================
// Avanzado 15 · Del EVENTO de dominio (lección 2) al mensaje en tiempo real.
//
// ColaTaller y ServicioInspeccion ya avisaban con eventos .NET; no saben nada de SignalR ni hace falta. Este servicio
// se suscribe al arrancar la aplicación y reenvía cada evento a los clientes con IHubContext (la forma de usar un
// hub desde FUERA de él: un hub vive lo que dura una llamada, IHubContext es un singleton).
//
// Al parar la aplicación se desuscribe: el que se suscribe es el responsable de desuscribirse (lección 2).
//
// Los manejadores son 'async void': es el ÚNICO sitio donde está bien (lección 7), porque la firma la impone el
// evento. Por eso llevan su propio try/catch: una excepción sin capturar en un async void tira el proceso.
// ============================================================================
public sealed class PuenteTallerSignalR(
    TallerEnVivo taller,
    ServicioInspeccion servicio,
    IHubContext<TallerHub, IClienteTaller> hub,
    ILogger<PuenteTallerSignalR> registro) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        taller.Cola.VehiculoLlegado += AlLlegar;
        taller.Cola.VehiculoAtendido += AlAtender;
        servicio.InspeccionCompletada += AlInspeccionar;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        taller.Cola.VehiculoLlegado -= AlLlegar;
        taller.Cola.VehiculoAtendido -= AlAtender;
        servicio.InspeccionCompletada -= AlInspeccionar;
        return Task.CompletedTask;
    }

    // La cola es información de la sala de espera: a TODOS los conectados.
    private async void AlLlegar(object? sender, VehiculoEnColaEventArgs e)
    {
        try
        {
            await hub.Clients.All.VehiculoEnCola(new TurnoDto(e.Posicion, Describir(e.Vehiculo), taller.Cola.EnEspera));
        }
        catch (Exception ex)
        {
            registro.LogError(ex, "No se pudo avisar de la llegada de {Vehiculo}", Describir(e.Vehiculo));
        }
    }

    private async void AlAtender(object? sender, VehiculoEnColaEventArgs e)
    {
        try
        {
            await hub.Clients.All.VehiculoAPasar(new TurnoDto(0, Describir(e.Vehiculo), taller.Cola.EnEspera));
        }
        catch (Exception ex)
        {
            registro.LogError(ex, "No se pudo avisar de que pasa {Vehiculo}", Describir(e.Vehiculo));
        }
    }

    // El resultado de la inspección: SOLO a quien sigue esa matrícula.
    private async void AlInspeccionar(object? sender, InspeccionCompletadaEventArgs e)
    {
        try
        {
            await hub.Clients.Group(Grupos.Vehiculo(Matricula.Parse(e.Informe.Matricula))).InspeccionTerminada(InspeccionDto.Desde(e.Informe));
        }
        catch (Exception ex)
        {
            registro.LogError(ex, "No se pudo enviar la inspección de {Matricula}", e.Informe.Matricula);
        }
    }

    private static string Describir(VehiculoMotorizado vehiculo) => $"{vehiculo.Marca} {vehiculo.Modelo}";
}
