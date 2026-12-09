using System.Diagnostics;
using AutoShop.Store.Campanas;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 22 · ValueTask
// https://www.netmentor.es/entrada/explicacion-valuetask
//
// Task<T> es una CLASE: cada método async que devuelve Task<T> crea un objeto en el heap, aunque el resultado ya
// estuviera listo. ValueTask<T> es un STRUCT que lleva dentro o el resultado (si ya está) o un Task / un
// IValueTaskSource (si hay que esperar). Si el método casi siempre termina sin esperar, se ahorra esa reserva.
//
// En el proyecto:
//   ICatalogoCampanas.BuscarAsync      pasa de Task<T> a ValueTask<T> (quien llama sigue haciendo 'await')
//   CatalogoCampanasEnCache            caché con caducidad: los aciertos se devuelven DENTRO del ValueTask
//   AddCatalogoCampanas(cache: ...)    la caché como opción del registro (lección 13)
//   CacheCampanasBenchmarks            Task frente a ValueTask en un acierto, con BenchmarkDotNet
//   .editorconfig                      CA2012 activada: los usos incorrectos de ValueTask no compilan
//
// Matices respecto al artículo:
//   - ValueTask no es "un Task más rápido". Si el método casi siempre espera de verdad (una llamada HTTP sin
//     caché), no gana nada, y tiene reglas: esperarlo UNA vez, no leer .Result antes de que termine, .AsTask()
//     para combinarlo (Task.WhenAll) o guardarlo. Por eso Task<T> sigue siendo lo normal.
//   - Si el resultado se repite, guardar el Task<T> completado y devolver siempre el mismo también evita la
//     reserva (el benchmark lo mide). ValueTask gana cuando el resultado cambia en cada llamada.
//   - Lo caro de un acierto aquí no es el Task: es buscar en el diccionario (unos 40 ns). Los 72 bytes por
//     llamada importan por volumen: menos basura → menos recolecciones.
// ============================================================================
public static class Avanzado22ValueTask
{
    private static readonly TimeSpan Latencia = TimeSpan.FromMilliseconds(150);

    public static async Task EjecutarAsync()
    {
        await Paso1PrimeraLlamadaYSiguientes();
        await Paso2MemoriaPorAcierto();
        await Paso3MuchasALaVezUnaSolaConsulta();
        await Paso4LasReglas();
    }

    private static (CatalogoCampanasEnCache Cache, CatalogoLento Origen) Montar()
    {
        CatalogoLento origen = new();
        return (new CatalogoCampanasEnCache(() => origen, TimeProvider.System, TimeSpan.FromMinutes(10)), origen);
    }

    private static async Task Paso1PrimeraLlamadaYSiguientes()
    {
        Console.WriteLine("\n--- Paso 1: la primera llamada espera al servicio; las siguientes, no ---");
        (CatalogoCampanasEnCache cache, CatalogoLento origen) = Montar();
        for (int i = 1; i <= 3; i++)
        {
            Stopwatch reloj = Stopwatch.StartNew();
            ValueTask<IReadOnlyList<CampanaRevision>> busqueda = cache.BuscarAsync("Seat", "León");
            bool yaEstaba = busqueda.IsCompleted;
            IReadOnlyList<CampanaRevision> campanas = await busqueda;
            Console.WriteLine($"Llamada {i}: completada al devolverla = {yaEstaba,-5} · {campanas.Count} campaña(s) en {reloj.Elapsed.TotalMilliseconds,6:F2} ms");
        }

        Console.WriteLine($"Consultas al servicio externo: {origen.Llamadas}");
    }

    private static async Task Paso2MemoriaPorAcierto()
    {
        Console.WriteLine("\n--- Paso 2: memoria reservada en 10.000 aciertos ---");
        (CatalogoCampanasEnCache cache, _) = Montar();
        await cache.BuscarAsync("Seat", "León");
        const int Veces = 10_000;

        long antes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < Veces; i++)
        {
            await cache.BuscarAsync("Seat", "León");
        }

        long conValueTask = GC.GetAllocatedBytesForCurrentThread() - antes;

        antes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < Veces; i++)
        {
            await ComoTask(cache);
        }

        long conTask = GC.GetAllocatedBytesForCurrentThread() - antes;
        Console.WriteLine($"ValueTask<T>: {conValueTask,9:N0} bytes");
        Console.WriteLine($"Task<T>:      {conTask,9:N0} bytes  ({conTask / Veces} por llamada: un Task.FromResult cada vez)");
    }

    // Lo que haría la caché con la interfaz en Task<T>.
    private static Task<IReadOnlyList<CampanaRevision>> ComoTask(CatalogoCampanasEnCache cache)
    {
        ValueTask<IReadOnlyList<CampanaRevision>> acierto = cache.BuscarAsync("Seat", "León");
        return acierto.IsCompletedSuccessfully ? Task.FromResult(acierto.Result) : acierto.AsTask();
    }

    private static async Task Paso3MuchasALaVezUnaSolaConsulta()
    {
        Console.WriteLine("\n--- Paso 3: 50 peticiones del mismo modelo a la vez, con la caché vacía ---");
        (CatalogoCampanasEnCache cache, CatalogoLento origen) = Montar();

        // .AsTask(): Task.WhenAll necesita Tasks. Es la forma correcta de combinar ValueTasks.
        IReadOnlyList<CampanaRevision>[] resultados = await Task.WhenAll(
            Enumerable.Range(0, 50).Select(_ => cache.BuscarAsync("Seat", "León").AsTask()));

        Console.WriteLine($"{resultados.Length} respuestas · consultas al servicio externo: {origen.Llamadas}");
    }

    private static async Task Paso4LasReglas()
    {
        Console.WriteLine("\n--- Paso 4: las reglas de ValueTask (CA2012 las comprueba al compilar) ---");
        (CatalogoCampanasEnCache cache, _) = Montar();

        // ✅ Esperarlo en el sitio, una vez.
        IReadOnlyList<CampanaRevision> campanas = await cache.BuscarAsync("Seat", "León");

        // ✅ Si hay que guardarlo o esperarlo varias veces: convertirlo UNA vez a Task y usar ese Task.
        Task<IReadOnlyList<CampanaRevision>> guardada = cache.BuscarAsync("Seat", "León").AsTask();
        Console.WriteLine($"await directo: {campanas.Count} · Task guardado, dos veces: {(await guardada).Count} y {(await guardada).Count}");

        Console.WriteLine("❌ ValueTask<T> v = ...; await v; await v;   ❌ v.Result sin haber terminado   ❌ descartarlo sin await");
        Console.WriteLine("   Si detrás hay un IValueTaskSource reutilizable (sockets, Channels), el segundo await puede ver OTRA operación.");
    }

    // Servicio externo simulado: tarda y cuenta las consultas.
    private sealed class CatalogoLento : ICatalogoCampanas
    {
        private int _llamadas;

        public int Llamadas => Volatile.Read(ref _llamadas);

        public async ValueTask<IReadOnlyList<CampanaRevision>> BuscarAsync(string marca, string modelo, CancellationToken cancelacion = default)
        {
            Interlocked.Increment(ref _llamadas);
            await Task.Delay(Latencia, cancelacion);
            return [new("RC-24-031", marca, modelo, "Revisión del airbag", new DateOnly(2024, 3, 1))];
        }
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 22)
// ============================================================================

// --- 1 · CA2012: guardar un ValueTask y esperarlo dos veces ---
// ValueTask<IReadOnlyList<CampanaRevision>> v = catalogo.BuscarAsync("Seat", "León"); await v; await v;

// --- 2 · CA2012: leer .Result de un ValueTask que puede no haber terminado ---
// IReadOnlyList<CampanaRevision> campanas = catalogo.BuscarAsync("Seat", "León").Result;

// --- 3 · CA2012: llamarlo y descartarlo sin esperarlo ---
// catalogo.BuscarAsync("Seat", "León");

// --- 4 · CS1503: Task.WhenAll no acepta ValueTask (solución: .AsTask() en cada uno) ---
// await Task.WhenAll(catalogo.BuscarAsync("Seat", "León"), catalogo.BuscarAsync("Seat", "Ibiza"));
