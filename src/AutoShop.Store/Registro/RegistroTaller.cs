using Microsoft.Extensions.Logging;

namespace AutoShop.Store.Registro;

// ============================================================================
// Avanzado 17 · Cómo funcionan los logs. https://www.netmentor.es/entrada/funcionamiento-logs
//
// Un log no es un Console.WriteLine: tiene NIVEL (Trace < Debug < Information < Warning < Error < Critical),
// CATEGORÍA (normalmente el nombre de la clase: ILogger<ServicioInspeccion>), un ID de evento y, sobre todo,
// PROPIEDADES. "Inspección de {Matricula}: aprobado {Aprobado}" no se guarda como un texto plano: se guarda la
// plantilla Y los valores por separado, y un sistema de logs (Seq, Elastic, Application Insights...) puede buscar
// "todas las inspecciones de 1234 BCD" sin analizar textos.
//
// [LoggerMessage]: el generador de código escribe estos métodos al compilar. Frente a _registro.LogInformation(...):
//   - la plantilla se analiza UNA vez (no en cada llamada) y los valores no se meten en un object[] (sin boxing);
//   - si el nivel está desactivado, no se hace NADA (ni formatear ni reservar memoria);
//   - el nombre del método documenta el evento y el EventId es estable para buscarlo y alertar sobre él.
// ============================================================================
internal static partial class RegistroTaller
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Information, Message = "Inspección registrada de {Matricula}: aprobado {Aprobado}, {Defectos} defecto(s)")]
    public static partial void InspeccionRegistrada(ILogger registro, string matricula, bool aprobado, int defectos);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Warning, Message = "No hay ningún vehículo con matrícula {Matricula}")]
    public static partial void VehiculoNoEncontrado(ILogger registro, string matricula);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Warning, Message = "Inspección rechazada: {Motivo}")]
    public static partial void InspeccionRechazada(ILogger registro, string motivo);

    // Debug: útil al investigar, demasiado detalle para producción (allí el nivel mínimo suele ser Information).
    [LoggerMessage(EventId = 1004, Level = LogLevel.Debug, Message = "Aviso enviado a {Destinatario}")]
    public static partial void AvisoEnviado(ILogger registro, string destinatario);

    // Un ÁMBITO con plantilla: en la consola sale como "=> Inspección de 1234 BCD" y en JSON como la propiedad Matricula.
    // DefineScope analiza la plantilla una sola vez (lo mismo que [LoggerMessage] hace con los mensajes).
    private static readonly Func<ILogger, string, IDisposable?> _ambitoInspeccion = LoggerMessage.DefineScope<string>("Inspección de {Matricula}");

    public static IDisposable? AmbitoInspeccion(ILogger registro, string matricula) => _ambitoInspeccion(registro, matricula);

    // Datos personales: un log se copia a muchos sitios y se guarda mucho tiempo. El email no se registra entero.
    public static string Enmascarar(string email)
    {
        int arroba = email.IndexOf('@', StringComparison.Ordinal);
        return arroba <= 1 ? "***" : $"{email[0]}***{email[arroba..]}";
    }
}
