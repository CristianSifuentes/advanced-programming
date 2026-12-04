using System.Diagnostics.CodeAnalysis;

namespace AutoShop.Store;

// Lección 18 · Dependencias detrás de INTERFACES.
// El servicio de inspección necesita leer y guardar vehículos, pero no le importa DÓNDE
// (una base de datos, un fichero, memoria). Depende del contrato, no de la implementación (DIP, lección 4).
// Eso es lo que permite sustituirlo por un mock en los tests.
public interface IRepositorioVehiculos
{
    VehiculoMotorizado? Buscar(string matricula);

    void GuardarInspeccion(string matricula, bool aprobado, DateTimeOffset fecha);
}

// Avisar al dueño (email, SMS...). En un test no queremos mandar emails de verdad.
public interface INotificador
{
    void Enviar(string destinatario, string mensaje);
}

// Lección 24 · El patrón Try con nulos, ANOTADO para el análisis de flujo.
// [NotNullWhen(true)] le dice al compilador: "si devuelvo true, el out NO es null".
// Así, dentro de 'if (repo.TryBuscar(m, out var v)) { v.Marca ... }' no hace falta '!' ni otra comprobación.
// Sin el atributo, v sería VehiculoMotorizado? también dentro del if → CS8602 al usarlo.
public static class RepositorioVehiculosExtensions
{
    public static bool TryBuscar(
        this IRepositorioVehiculos repositorio,
        string matricula,
        [NotNullWhen(true)] out VehiculoMotorizado? vehiculo)
    {
        ArgumentNullException.ThrowIfNull(repositorio);
        vehiculo = repositorio.Buscar(matricula);
        return vehiculo is not null;
    }
}
