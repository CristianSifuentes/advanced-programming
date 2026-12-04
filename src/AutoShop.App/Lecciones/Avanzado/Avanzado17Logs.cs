using System.Text.Encodings.Web;
using AutoShop.Store;
using AutoShop.Store.Inspeccion;
using Microsoft.Extensions.Logging;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 17 · Cómo funcionan los logs
// https://www.netmentor.es/entrada/funcionamiento-logs
//
// ILoggerFactory crea ILogger por CATEGORÍA; cada log pasa por los FILTROS (nivel mínimo por categoría) y llega a
// los PROVEEDORES (consola, JSON, OpenTelemetry, Seq...). El código que registra no sabe adónde va.
//
// En el proyecto:
//   Store/Registro/RegistroTaller   eventos con [LoggerMessage]: plantilla, nivel y EventId fijos, sin coste si
//                                   el nivel está desactivado; el email se enmascara
//   ServicioInspeccion              ILogger opcional (NullLogger por defecto); ámbito con la matrícula
//   AutoShop.Api                    appsettings.json con niveles por categoría; JSON fuera de Development
//   LogsTests                       FakeLogger: se comprueban nivel, EventId, propiedades y ámbitos
//
// Matices respecto al artículo:
//   - Plantilla, no interpolación: LogInformation($"... {matricula}") pierde la propiedad (queda un texto) y formatea
//     aunque el nivel esté desactivado. El analizador CA2254 lo avisa.
//   - Desde .NET 11 ILogger viene en el framework base: el dominio no necesita ningún paquete para registrar.
//   - Los Console.WriteLine de Vehiculo.Inspeccionar() son del curso intermedio (polimorfismo) y se quedan: no son
//     logs, son lo que esas lecciones enseñan. El código nuevo registra con ILogger.
// ============================================================================
public static class Avanzado17Logs
{
    public static async Task EjecutarAsync()
    {
        await Paso1LogsEstructuradosConAmbito();
        await Paso2ElMismoLogEnJson();
        Paso3FiltrosPorNivelYCategoria();
        Paso4PlantillaFrenteAInterpolacion();
    }

    private static async Task Paso1LogsEstructuradosConAmbito()
    {
        Console.WriteLine("\n--- Paso 1: logs con nivel, categoría, EventId y ámbito ---");
        using ILoggerFactory fabrica = LoggerFactory.Create(b => b
            .SetMinimumLevel(LogLevel.Debug)
            .AddSimpleConsole(o => { o.IncludeScopes = true; o.SingleLine = true; o.TimestampFormat = "HH:mm:ss "; }));
        await InspeccionarDosAsync(fabrica);
    }

    private static async Task Paso2ElMismoLogEnJson()
    {
        Console.WriteLine("\n--- Paso 2: el mismo log como JSON (lo que lee un sistema de logs) ---");
        using ILoggerFactory fabrica = LoggerFactory.Create(b => b
            .SetMinimumLevel(LogLevel.Information)
            // Encoder relajado solo para leerlo aquí ("Inspección" en vez de "Inspecci\u00F3n"); el JSON es válido igual.
            .AddJsonConsole(o => { o.IncludeScopes = true; o.JsonWriterOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }; }));
        await InspeccionarDosAsync(fabrica);
    }

    private static async Task InspeccionarDosAsync(ILoggerFactory fabrica)
    {
        RepositorioVehiculosEnMemoria repositorio = new();
        repositorio.Registrar("1234 BCD", new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));
        ServicioInspeccion servicio = new(repositorio, new NotificadorSilencioso(), TimeProvider.System, fabrica.CreateLogger<ServicioInspeccion>());

        await servicio.InspeccionarAsync("1234-bcd", ["Frenos"], "ana.garcia@example.com");
        await servicio.IntentarInspeccionarAsync("0000 BBB", new Inspector(), "ana.garcia@example.com");
        await Task.Delay(100);   // el proveedor de consola escribe desde su propio hilo: se le da tiempo antes de seguir
    }

    // Paso 3: la configuración decide qué se ve. Las reglas más específicas (por prefijo de categoría) ganan.
    private static void Paso3FiltrosPorNivelYCategoria()
    {
        Console.WriteLine("\n--- Paso 3: filtros por nivel y categoría ---");
        using ILoggerFactory fabrica = LoggerFactory.Create(b => b
            .SetMinimumLevel(LogLevel.Warning)                         // por defecto: solo Warning o más
            .AddFilter("AutoShop", LogLevel.Debug)                      // lo nuestro, con detalle
            .AddSimpleConsole(o => o.SingleLine = true));

        ILogger nuestro = fabrica.CreateLogger("AutoShop.Store.ServicioInspeccion");
        ILogger ajeno = fabrica.CreateLogger("Microsoft.AspNetCore.Routing");
        Console.WriteLine($"AutoShop.* Debug activo: {nuestro.IsEnabled(LogLevel.Debug)} · Microsoft.* Information activo: {ajeno.IsEnabled(LogLevel.Information)}");
    }

    // Paso 4: con el nivel desactivado, la interpolación se formatea igual (y se tira); la plantilla, no.
    private static void Paso4PlantillaFrenteAInterpolacion()
    {
        Console.WriteLine("\n--- Paso 4: plantilla frente a interpolación ---");
        using ILoggerFactory fabrica = LoggerFactory.Create(b => b.SetMinimumLevel(LogLevel.Information));
        ILogger registro = fabrica.CreateLogger("Demo");
        CaroDeFormatear valor = new();

#pragma warning disable CA2254, CA1848 // a propósito: es lo que NO hay que hacer
        registro.LogDebug($"Interpolado: {valor}");
#pragma warning restore CA2254, CA1848
        int trasInterpolar = valor.Veces;
#pragma warning disable CA1848
        registro.LogDebug("Plantilla: {Valor}", valor);
#pragma warning restore CA1848
        Console.WriteLine($"LogDebug desactivado · ToString() llamado con interpolación: {trasInterpolar} vez · con plantilla: {valor.Veces - trasInterpolar} veces");
    }

    private sealed class CaroDeFormatear
    {
        public int Veces { get; private set; }

        public override string ToString()
        {
            Veces++;
            return "(muy caro)";
        }
    }

    private sealed class NotificadorSilencioso : INotificador
    {
        public Task EnviarAsync(string destinatario, string mensaje, CancellationToken cancelacion = default) => Task.CompletedTask;
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 17)
// ============================================================================

// --- 1 · CS0501 + LOGGEN006: un método [LoggerMessage] tiene que ser 'partial' (el cuerpo lo escribe el generador) ---
// [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Hola {Nombre}")]
// static void Saludar(ILogger l, string nombre);   (en una clase static partial)

// --- 2 · LOGGEN004: falta el parámetro ILogger (o un campo ILogger en la clase) ---
// [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Hola {Nombre}")]
// static partial void Saludar(string nombre);

// --- 3 · LOGGEN010: la plantilla usa {Apellido} y no hay ningún parámetro con ese nombre ---
// [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Hola {Nombre} {Apellido}")]
// static partial void Saludar(ILogger l, string nombre);
// (Con LogInformation("Hola {Nombre} {Apellido}", nombre) no hay ningún aviso: el error sale al ejecutar o nunca.)
