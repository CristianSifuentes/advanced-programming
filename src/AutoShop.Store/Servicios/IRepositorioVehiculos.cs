using System.Diagnostics.CodeAnalysis;

namespace AutoShop.Store;

// Lección 18 · Dependencias detrás de INTERFACES.
// El servicio de inspección necesita leer y guardar vehículos, pero no le importa DÓNDE
// (una base de datos, un fichero, memoria). Depende del contrato, no de la implementación (DIP, lección 4).
// Eso es lo que permite sustituirlo por un mock en los tests.
//
// Avanzado 07 · ASÍNCRONO. Desde la lección 6 hay una implementación con MySQL: buscar es una ida y vuelta por la
// red. Con métodos síncronos, el hilo se queda BLOQUEADO esperando la respuesta sin hacer nada; con Task, el hilo
// se libera mientras tanto y la continuación se ejecuta cuando llega la respuesta (lección 24: qué pasa en la CPU).
// Convenciones:
//   - Sufijo Async y retorno Task / Task<T>.
//   - CancellationToken como ÚLTIMO parámetro, con valor por defecto: quien llama puede cancelar (una petición
//     HTTP abortada, un apagado de la aplicación...) y la cancelación llega hasta el driver de la base de datos.
public interface IRepositorioVehiculos
{
    Task<VehiculoMotorizado?> BuscarAsync(string matricula, CancellationToken cancelacion = default);

    Task GuardarInspeccionAsync(string matricula, bool aprobado, DateTimeOffset fecha, CancellationToken cancelacion = default);
}

// Avisar al dueño (email, SMS...). En un test no queremos mandar emails de verdad.
// Avanzado 07 · Enviar un email también es entrada/salida: asíncrono.
public interface INotificador
{
    Task EnviarAsync(string destinatario, string mensaje, CancellationToken cancelacion = default);
}

// Lección 24 · El patrón Try con nulos, ANOTADO para el análisis de flujo.
// [NotNullWhen(true)] le dice al compilador: "si devuelvo true, el out NO es null".
// Así, dentro de 'if (repo.TryBuscar(m, out var v)) { v.Marca ... }' no hace falta '!' ni otra comprobación.
// Sin el atributo, v sería VehiculoMotorizado? también dentro del if → CS8602 al usarlo.
//
// Avanzado 07 · Un método async no puede tener parámetros 'out' (CS1988): el valor aún no existe cuando el
// método devuelve el Task. Por eso TryBuscar ya no extiende la interfaz (asíncrona) sino el repositorio EN MEMORIA,
// que puede responder al momento. Para el caso asíncrono se usa el valor devuelto: 'await BuscarAsync(...) is { } v'.
public static class RepositorioVehiculosExtensions
{
    public static bool TryBuscar(
        this RepositorioVehiculosEnMemoria repositorio,
        string matricula,
        [NotNullWhen(true)] out VehiculoMotorizado? vehiculo)
    {
        ArgumentNullException.ThrowIfNull(repositorio);
        vehiculo = repositorio.Buscar(matricula);
        return vehiculo is not null;
    }
}
