using AutoShop.Store;
using AutoShop.Store.Eventos;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 02 · Eventos
// https://www.netmentor.es/entrada/events-chsarp
//
// Un evento es un delegado (lección 1) con una restricción: desde fuera solo se puede hacer += y -=.
//
// En el proyecto:
//   ColaTaller.VehiculoLlegado / VehiculoAtendido      eventos "field-like" (el compilador crea el campo)
//   ColaTaller.ColaLlena                                evento con accesores add / remove propios
//   ServicioInspeccion.InspeccionCompletada            publica cada informe
//   PanelTurnos, EstadisticasInspeccion                suscriptores; el panel se desuscribe en Dispose
//
// Matices respecto al artículo:
//   - Se usa EventHandler<TArgs> en vez de declarar un delegado propio para cada evento: es la convención
//     de .NET y la que esperan las herramientas (diseñadores, Rx, analizadores).
//   - Los manejadores se ejecutan de forma SÍNCRONA, en el hilo de quien lanza el evento y en orden de
//     suscripción. Si uno lanza una excepción, los siguientes NO se ejecutan (paso 3).
//   - Un evento mantiene vivos a sus suscriptores: hay que desuscribirse (paso 4).
// ============================================================================
public static class Avanzado02Eventos
{
    public static async Task EjecutarAsync()
    {
        Paso1Suscribirse();
        Paso2EventoFrenteACampo();
        Paso3ExcepcionEnUnManejador();
        Paso4Desuscribirse();
        Paso5AccesoresPropios();
        await Paso6EventosDelServicio();
    }

    private static Coche NuevoCoche(string modelo) => new("Seat", modelo, 200m, 4, 110m, "Gasolina", "Delantera");

    private static void Paso1Suscribirse()
    {
        Console.WriteLine("\n--- Paso 1: suscribirse con += ---");
        ColaTaller cola = new(3);
        using PanelTurnos panel = new(cola);
        cola.VehiculoLlegado += (sender, e) => Console.WriteLine($"  [lambda] llega {e.Vehiculo.Modelo}, posición {e.Posicion}");

        cola.Llegar(NuevoCoche("Ibiza"));
        cola.Llegar(NuevoCoche("León"));
        cola.TryAtenderSiguiente(out _);

        Console.WriteLine("Pantalla de turnos:");
        foreach (string linea in panel.Pantalla)
        {
            Console.WriteLine($"  {linea}");
        }
    }

    // Paso 2: por qué 'event'. Con un campo delegado público cualquiera puede pisar a los demás.
    private static void Paso2EventoFrenteACampo()
    {
        Console.WriteLine("\n--- Paso 2: evento frente a campo delegado público ---");
        TimbreSinEvento timbre = new();
        timbre.AlSonar += () => Console.WriteLine("  avisar al mecánico");
        timbre.AlSonar += () => Console.WriteLine("  encender la luz");
        timbre.AlSonar = () => Console.WriteLine("  (alguien hizo = en vez de +=: los dos anteriores se han perdido)");
        timbre.AlSonar();   // y además cualquiera puede "hacerlo sonar" desde fuera
        Console.WriteLine("Con 'event', esas dos últimas líneas no compilan (CS0079, laboratorio 1 y 2).");
    }

    private static void Paso3ExcepcionEnUnManejador()
    {
        Console.WriteLine("\n--- Paso 3: una excepción en un manejador corta la cadena ---");
        ColaTaller cola = new(3);
        cola.VehiculoLlegado += (_, _) => throw new InvalidOperationException("la pantalla está apagada");
        cola.VehiculoLlegado += (_, e) => Console.WriteLine($"  SMS al cliente de {e.Vehiculo.Modelo}");

        try
        {
            cola.Llegar(NuevoCoche("Arona"));
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"Llegar lanzó: {ex.Message}. El SMS no se envió, pero el coche SÍ está en la cola: EnEspera = {cola.EnEspera}");
        }
        // Por eso el evento se lanza DESPUÉS de cambiar el estado (el coche ya entró) y por eso un manejador
        // no debería dejar escapar excepciones. Si el editor necesita aislarlos, recorre GetInvocationList().
    }

    private static void Paso4Desuscribirse()
    {
        Console.WriteLine("\n--- Paso 4: desuscribirse ---");
        ColaTaller cola = new(3);
        int avisos = 0;

        EventHandler<VehiculoEnColaEventArgs> contar = (_, _) => avisos++;
        cola.VehiculoLlegado += contar;
        cola.VehiculoLlegado += (_, _) => avisos++;
        cola.VehiculoLlegado -= (_, _) => avisos++;   // NO quita nada: es una lambda NUEVA, otro delegado

        cola.Llegar(NuevoCoche("Ibiza"));
        cola.VehiculoLlegado -= contar;               // esta sí: es el mismo delegado que se sumó
        cola.Llegar(NuevoCoche("León"));
        Console.WriteLine($"Avisos: {avisos} (2 del primer coche, 1 del segundo: la lambda anónima sigue suscrita)");

        PanelTurnos panel = new(cola);
        panel.Dispose();                              // se desuscribe: la cola ya no lo mantiene vivo
        cola.Llegar(NuevoCoche("Arona"));
        Console.WriteLine($"Panel tras Dispose: {panel.Pantalla.Count} líneas");
    }

    private static void Paso5AccesoresPropios()
    {
        Console.WriteLine("\n--- Paso 5: add / remove propios ---");
        ColaTaller cola = new(1);
        int avisos = 0;
        EventHandler<ColaLlenaEventArgs> manejador = (_, e) =>
        {
            avisos++;
            Console.WriteLine($"  cola llena ({e.Plazas} plazas): {e.Rechazado.Modelo} se queda fuera");
        };

        cola.ColaLlena += manejador;
        cola.ColaLlena += manejador;   // ignorado por el accesor add
        cola.Llegar(NuevoCoche("Ibiza"));
        cola.Llegar(NuevoCoche("León"));
        Console.WriteLine($"Avisos de cola llena: {avisos} (el mismo manejador se suscribió dos veces)");
    }

    private static async Task Paso6EventosDelServicio()
    {
        Console.WriteLine("\n--- Paso 6: InspeccionCompletada ---");
        RepositorioVehiculosEnMemoria repositorio = new();
        repositorio.Registrar("1234 BCD", NuevoCoche("León"));
        ServicioInspeccion servicio = new(repositorio, new NotificadorSilencioso(), TimeProvider.System);
        EstadisticasInspeccion estadisticas = new();
        estadisticas.Escuchar(servicio);

        await servicio.InspeccionarAsync("1234 BCD", [], "dueno@example.com");
        await servicio.InspeccionarAsync("1234 BCD", ["Luces"], "dueno@example.com");
        Console.WriteLine($"Favorables: {estadisticas.Favorables} · Desfavorables: {estadisticas.Desfavorables}");
    }

    private sealed class TimbreSinEvento
    {
        public Action AlSonar = () => { };   // campo público: lo que 'event' evita
    }

    private sealed class NotificadorSilencioso : INotificador
    {
        public Task EnviarAsync(string destinatario, string mensaje, CancellationToken cancelacion = default) => Task.CompletedTask;
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 02)
// ============================================================================

// --- 1 · CS0079: desde fuera, un evento solo puede aparecer a la izquierda de += o -= ---
// ColaTaller cola = new(3);
// cola.VehiculoLlegado = null;

// --- 2 · CS0079: tampoco se puede lanzar desde fuera ---
// cola.VehiculoLlegado?.Invoke(cola, new VehiculoEnColaEventArgs(null!, 1));
// (Dentro de ColaTaller sí: allí el nombre de un evento "field-like" se refiere a su campo oculto.)

// --- 3 · CS0079 incluso DENTRO de la clase si el evento tiene add / remove propios ---
// En ColaTaller.Llegar:  ColaLlena?.Invoke(this, ...);
// Un evento con accesores no tiene campo detrás: se invoca el campo privado (_colaLlena), no el evento.

// --- 4 · CS1593: la lambda no encaja con EventHandler<TArgs> ---
// cola.VehiculoLlegado += (VehiculoEnColaEventArgs e) => { };
// EventHandler<T> recibe DOS parámetros: (object? sender, T e).
