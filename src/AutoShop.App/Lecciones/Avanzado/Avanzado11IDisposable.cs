using System.Runtime.CompilerServices;
using System.Text;
using AutoShop.Store.Recursos;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 11 · Implementar IDisposable
// https://www.netmentor.es/entrada/implementar-idisposable
//
// El GC libera MEMORIA, y lo hace cuando quiere. Todo lo demás (ficheros, conexiones, semáforos, suscripciones a
// eventos, un elevador prestado) hay que devolverlo explícitamente y en el momento: para eso está Dispose.
// 'using' lo garantiza: es un try/finally que el compilador escribe por ti.
//
// En el proyecto:
//   ElevadoresTaller / ReservaElevador   Dispose como "devolver lo prestado"; idempotente y seguro entre hilos
//   DiarioTaller / DiarioJornada         el patrón completo heredable: Dispose(bool) y DisposeAsyncCore
//   PanelTurnos (lección 2)              Dispose para desuscribirse de un evento
//   RepositorioVehiculosMySql (lección 6) 'await using' de conexiones, comandos y lectores
//
// Matices respecto al artículo:
//   - El finalizador (~Clase) NO es parte normal del patrón: solo para recursos no administrados que la clase
//     posee directamente, y hoy se envuelven en un SafeHandle. Paso 4 muestra por qué no es un sustituto de Dispose.
//   - Una clase sellada y con recursos administrados solo necesita un Dispose sencillo (ElevadoresTaller). El
//     Dispose(bool) virtual es para clases que se heredan (DiarioTaller).
//   - IAsyncDisposable cuando liberar implica E/S (vaciar un búfer a disco, cerrar una conexión de red).
// ============================================================================
public static class Avanzado11IDisposable
{
    public static async Task EjecutarAsync()
    {
        await Paso1UsingDevuelveSiempre();
        Paso2ElBuferQueNoLlega();
        await Paso3PatronHeredable();
        Paso4ElFinalizadorNoEsDispose();
    }

    private static async Task Paso1UsingDevuelveSiempre()
    {
        Console.WriteLine("\n--- Paso 1: using devuelve el elevador aunque falle la reparación ---");
        using ElevadoresTaller elevadores = new(2);

        try
        {
            using ReservaElevador reserva = await elevadores.ReservarAsync();
            Console.WriteLine($"Coche subido: libres {elevadores.Libres} de {elevadores.Total}");
            throw new InvalidOperationException("se rompe una herramienta");
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"Excepción ({ex.Message}) · libres después: {elevadores.Libres} (el finally de 'using' lo devolvió)");
        }

        ReservaElevador sinUsing = await elevadores.ReservarAsync();
        sinUsing.Dispose();
        sinUsing.Dispose();
        Console.WriteLine($"Dispose dos veces sobre la misma reserva → libres {elevadores.Libres}: solo se devuelve una vez");
    }

    private static void Paso2ElBuferQueNoLlega()
    {
        Console.WriteLine("\n--- Paso 2: sin Dispose, lo escrito puede no llegar ---");
        using MemoryStream fichero = new();
        DiarioTaller diario = new(fichero, dejarAbierto: true);
        diario.Anotar("Entra el Seat León 1234 BCD");
        Console.WriteLine($"Tras Anotar: {fichero.Length} bytes en el destino (está en el búfer del StreamWriter)");
        diario.Dispose();
        Console.WriteLine($"Tras Dispose: {fichero.Length} bytes · ¿se puede seguir usando? {Intentar(() => diario.Anotar("otra"))}");
    }

    private static async Task Paso3PatronHeredable()
    {
        Console.WriteLine("\n--- Paso 3: la derivada se libera primero, la base después ---");
        using MemoryStream fichero = new();
        await using (DiarioJornada jornada = new(fichero, dejarAbierto: true))
        {
            await jornada.AnotarAsync("Entra el Seat León 1234 BCD");
            await jornada.AnotarAsync("Sale el Seat León 1234 BCD");
        }   // DisposeAsync → DisposeAsyncCore de DiarioJornada (escribe el cierre) → el de DiarioTaller (cierra)

        foreach (string linea in Encoding.UTF8.GetString(fichero.ToArray()).Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries))
        {
            Console.WriteLine($"  {linea}");
        }
    }

    // Paso 4: un objeto con finalizador que nadie libera. El GC lo finaliza, pero CUÁNDO lo decide él.
    private static void Paso4ElFinalizadorNoEsDispose()
    {
        Console.WriteLine("\n--- Paso 4: el finalizador no sustituye a Dispose ---");
        CrearYOlvidar();
        Console.WriteLine($"Objeto olvidado; ¿finalizado ya? {ConFinalizador.Finalizados > 0}");
        GC.Collect();
        GC.WaitForPendingFinalizers();   // forzarlo así solo tiene sentido en una demostración
        Console.WriteLine($"Tras forzar una recolección: finalizados = {ConFinalizador.Finalizados}");
        Console.WriteLine("En una aplicación real nadie llama a GC.Collect: el recurso quedaría ocupado un tiempo indeterminado.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]   // para que ninguna variable local lo mantenga vivo
    private static void CrearYOlvidar() => _ = new ConFinalizador();

    private static string Intentar(Action accion)
    {
        try
        {
            accion();
            return "sí";
        }
        catch (ObjectDisposedException)
        {
            return "no, ObjectDisposedException";
        }
    }

    private sealed class ConFinalizador
    {
        private static int _finalizados;

        public static int Finalizados => Volatile.Read(ref _finalizados);

        ~ConFinalizador() => Interlocked.Increment(ref _finalizados);   // se ejecuta en el hilo del finalizador
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 11)
// ============================================================================

// --- 1 · CS1674: 'using' solo con tipos IDisposable ---
// using Coche c = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera");

// --- 2 · CS8417: 'await using' necesita IAsyncDisposable (o un DisposeAsync accesible) ---
// await using ElevadoresTaller e = new(1);   // ElevadoresTaller solo es IDisposable

// --- 3 · CS1656: una variable de 'using' no se puede reasignar (el finally liberaría otro objeto) ---
// using ElevadoresTaller e = new(1); e = new(2);

// --- 4 · CS0506: Dispose() de DiarioTaller no es virtual; las derivadas sobrescriben Dispose(bool) ---
// class Diario2(Stream s) : DiarioTaller(s) { public override void Dispose() { } }
