using AutoShop.Store;
using Microsoft.AspNetCore.SignalR;

namespace AutoShop.Api.TiempoReal;

// ============================================================================
// Avanzado 15 · Aplicaciones en tiempo real con SignalR.
// https://www.netmentor.es/entrada/aplicaciones-tiempo-real-signalr
//
// Un HUB es el punto de encuentro: los clientes se conectan (WebSockets si se puede; si no, Server-Sent Events o
// long polling, SignalR lo negocia solo) y el servidor les "llama" métodos a ELLOS sin que pregunten.
//
// Hub<IClienteTaller> (hub FUERTEMENTE TIPADO): en lugar de Clients.All.SendAsync("VehiculoEnCola", turno), con el
// nombre del método en un string que nadie comprueba, se escribe Clients.All.VehiculoEnCola(turno). Si se renombra
// el método, el compilador avisa en el servidor (el cliente JavaScript, eso sí, sigue usando el nombre).
//
// GRUPOS: el resultado de una inspección es del propietario, no de toda la sala de espera. Quien quiere seguir su
// vehículo llama a SeguirVehiculo("1234 BCD") y entra en el grupo de esa matrícula; solo ese grupo lo recibe.
// ============================================================================
public sealed class TallerHub : Hub<IClienteTaller>
{
    public const string Ruta = "/hubs/taller";

    // Los métodos públicos del hub los puede invocar el cliente: connection.invoke("SeguirVehiculo", "1234 BCD").
    public async Task<string> SeguirVehiculo(string matricula)
    {
        // HubException: su mensaje SÍ llega al cliente. Cualquier otra excepción llega como un error genérico
        // (para no filtrar detalles internos), salvo que se active EnableDetailedErrors.
        if (!Matricula.TryParse(matricula, null, out Matricula clave))
        {
            throw new HubException($"'{matricula}' no es una matrícula válida.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, Grupos.Vehiculo(clave));
        return clave;   // la matrícula normalizada: el cliente sabe exactamente qué sigue
    }

    public Task DejarDeSeguir(string matricula) =>
        Matricula.TryParse(matricula, null, out Matricula clave)
            ? Groups.RemoveFromGroupAsync(Context.ConnectionId, Grupos.Vehiculo(clave))
            : Task.CompletedTask;

    // Al desconectarse, SignalR saca la conexión de todos sus grupos: no hay que limpiarlos a mano.
}

// Lo que el SERVIDOR puede llamar en los clientes. Cada método es un mensaje.
public interface IClienteTaller
{
    Task VehiculoEnCola(TurnoDto turno);

    Task VehiculoAPasar(TurnoDto turno);

    Task InspeccionTerminada(InspeccionDto inspeccion);
}

// Los mensajes viajan como JSON: tipos simples, sin el objeto de dominio entero (que arrastraría al propietario,
// su email...). Lo que se envía por la red es un CONTRATO: se decide qué sale.
public sealed record TurnoDto(int Posicion, string Vehiculo, int EnEspera);

public sealed record InspeccionDto(string Matricula, bool Aprobado, DateTimeOffset Fecha, DateTimeOffset? FechaLimite, IReadOnlyList<string> Defectos)
{
    public static InspeccionDto Desde(InformeInspeccion informe) =>
        new(informe.Matricula, informe.Aprobado, informe.Fecha, informe.FechaLimiteReparacion, informe.Defectos);
}

public static class Grupos
{
    public static string Vehiculo(Matricula matricula) => $"vehiculo:{matricula}";
}
