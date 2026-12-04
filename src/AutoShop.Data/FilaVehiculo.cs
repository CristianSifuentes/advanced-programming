using System.Globalization;
using AutoShop.Store;
using AutoShop.Store.Textos;

namespace AutoShop.Data;

// Avanzado 06 · Una FILA de la tabla vehiculos tal cual: tipos de la base de datos, sin reglas del dominio.
// Separar la fila del objeto de dominio permite probar la conversión sin base de datos (MapeadorVehiculosTests)
// y que el dominio no dependa de cómo se guarda.
internal sealed record FilaVehiculo(
    string Matricula,
    string Tipo,
    string Marca,
    string Modelo,
    decimal VelocidadMaxima,
    int NumeroRuedas,
    decimal PotenciaMotor,
    string TipoCombustible,
    string? Traccion,
    int? Cilindrada,
    decimal? CapacidadCarga,
    int? NumeroEjes,
    decimal? CargaActual,
    string? PropietarioNif,
    string? PropietarioNombre,
    string? PropietarioEmail,
    string? PropietarioIdioma);

internal static class MapeadorVehiculos
{
    public static VehiculoMotorizado ADominio(FilaVehiculo fila)
    {
        ArgumentNullException.ThrowIfNull(fila);
        VehiculoMotorizado vehiculo = fila.Tipo switch
        {
            "Coche" => new Coche(fila.Marca, fila.Modelo, fila.VelocidadMaxima, fila.NumeroRuedas, fila.PotenciaMotor,
                fila.TipoCombustible, fila.Traccion ?? string.Empty),
            "Moto" => new Moto(fila.Marca, fila.Modelo, fila.VelocidadMaxima, fila.NumeroRuedas, fila.PotenciaMotor,
                fila.TipoCombustible, fila.Cilindrada ?? throw Incompleta(fila, "cilindrada")),
            "Camion" => CrearCamion(fila),
            _ => throw new InvalidOperationException($"Tipo de vehículo desconocido en la base de datos: '{fila.Tipo}'."),
        };

        if (fila.PropietarioNif is not null && fila.PropietarioNombre is not null)
        {
            vehiculo.Propietario = new Cliente(fila.PropietarioNif, fila.PropietarioNombre, fila.PropietarioEmail)
            {
                // Avanzado 14 · Se guarda el NOMBRE de la cultura ("pt-PT"), nunca un número ni el texto traducido.
                // GetCultureInfo devuelve una instancia compartida y de solo lectura (más barata que new CultureInfo).
                Idioma = fila.PropietarioIdioma is { } idioma ? CultureInfo.GetCultureInfo(idioma) : TextosTaller.IdiomaPorDefecto,
            };
        }

        return vehiculo;
    }

    public static FilaVehiculo AFila(Matricula matricula, VehiculoMotorizado vehiculo)
    {
        ArgumentNullException.ThrowIfNull(vehiculo);
        return new FilaVehiculo(
            matricula,
            vehiculo switch
            {
                Coche => "Coche",
                Moto => "Moto",
                Camion => "Camion",
                _ => throw new NotSupportedException($"No se sabe guardar un {vehiculo.GetType().Name}."),
            },
            vehiculo.Marca,
            vehiculo.Modelo,
            vehiculo.VelocidadMaxima,
            vehiculo.NumeroRuedas,
            vehiculo.PotenciaMotor,
            vehiculo.TipoCombustible,
            (vehiculo as Coche)?.Traccion,
            (vehiculo as Moto)?.Cilindrada,
            (vehiculo as Camion)?.CapacidadCarga,
            (vehiculo as Camion)?.NumeroEjes,
            (vehiculo as Camion)?.CargaActual,
            vehiculo.Propietario?.Nif,
            vehiculo.Propietario?.Nombre,
            vehiculo.Propietario?.Email,
            vehiculo.Propietario?.Idioma.Name);
    }

    private static Camion CrearCamion(FilaVehiculo fila)
    {
        Camion camion = new(fila.Marca, fila.Modelo, fila.VelocidadMaxima, fila.PotenciaMotor, fila.TipoCombustible,
            fila.CapacidadCarga ?? throw Incompleta(fila, "capacidad_carga"),
            fila.NumeroEjes ?? throw Incompleta(fila, "numero_ejes"));

        // La carga se restaura pasando por las reglas del dominio (Cargar valida que quepa), no asignándola a la fuerza.
        if (fila.CargaActual is > 0m and decimal carga)
        {
            camion.Cargar(carga);
        }

        return camion;
    }

    private static InvalidOperationException Incompleta(FilaVehiculo fila, string columna) =>
        new($"El {fila.Tipo} {fila.Matricula} no tiene '{columna}' en la base de datos.");
}
