using System.Diagnostics;
using System.Text;
using AutoShop.Store;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 05 · Rendimiento de una aplicación
// https://www.netmentor.es/entrada/rendimiento-csharp
//
// Regla de oro: primero MEDIR, después optimizar lo que de verdad está en el camino caliente, y comprobar con
// tests que la versión rápida hace lo mismo que la lenta.
//
// En el proyecto:
//   Patrones.NormalizarMatricula        regex → ReadOnlySpan<char> + SearchValues + string.Create
//   Inspector.Revisar / TotalReglas     GetInvocationList() → Delegate.EnumerateInvocationList (sin arrays)
//   benchmarks/AutoShop.Benchmarks      BenchmarkDotNet con [MemoryDiagnoser]: tiempo y memoria por operación
//   RendimientoTests                    la versión rápida da el mismo resultado que la original
//
// Matices respecto al artículo:
//   - Stopwatch sirve para una idea aproximada (paso 1), no para comparar nanosegundos: no calienta el JIT,
//     no repite hasta que el resultado sea estable y no mide memoria. Para eso está BenchmarkDotNet.
//   - En .NET el tiempo y la MEMORIA van juntos: cada objeto reservado acaba costando una recolección.
//     Muchas optimizaciones consisten en reservar menos, no en "hacer menos cálculos".
// ============================================================================
public static class Avanzado05Rendimiento
{
    private const int Repeticiones = 100_000;

    public static Task EjecutarAsync()
    {
        Paso1MedirBien();
        Paso2ConcatenarFrenteAStringBuilder();
        Paso3CapacidadDeLasListas();
        Paso4RegexFrenteASpans();
        return Task.CompletedTask;
    }

    // Paso 1: Stopwatch.GetTimestamp es el reloj de alta resolución. DateTime.Now no sirve para medir.
    private static void Paso1MedirBien()
    {
        Console.WriteLine("\n--- Paso 1: cómo medir ---");
        Console.WriteLine($"Resolución de Stopwatch: {1_000_000_000.0 / Stopwatch.Frequency:F1} ns por tic · ¿alta resolución? {Stopwatch.IsHighResolution}");

        long inicio = Stopwatch.GetTimestamp();     // sin crear un objeto Stopwatch
        _ = Patrones.NormalizarMatricula("1234-bcd");
        TimeSpan primera = Stopwatch.GetElapsedTime(inicio);

        inicio = Stopwatch.GetTimestamp();
        _ = Patrones.NormalizarMatricula("1234-bcd");
        TimeSpan segunda = Stopwatch.GetElapsedTime(inicio);

        Console.WriteLine($"Primera llamada: {primera.TotalMicroseconds:F1} µs · segunda: {segunda.TotalMicroseconds:F1} µs");
        Console.WriteLine("La primera incluye compilar el método (JIT). Por eso un benchmark serio calienta antes de medir.");
    }

    // Paso 2: += sobre un string crea un string NUEVO cada vez (los strings son inmutables).
    private static void Paso2ConcatenarFrenteAStringBuilder()
    {
        Console.WriteLine("\n--- Paso 2: concatenar frente a StringBuilder ---");
        string[] lineas = [.. Enumerable.Range(1, 500).Select(i => $"{i:D4} BCD: favorable")];

        (TimeSpan tiempo, long bytes) concatenar = Medir(() =>
        {
            string informe = string.Empty;
            foreach (string linea in lineas)
            {
                informe += linea + "\n";   // copia TODO lo anterior en cada vuelta: O(n²)
            }
            return informe.Length;
        });

        (TimeSpan tiempo, long bytes) builder = Medir(() =>
        {
            StringBuilder informe = new(capacity: lineas.Length * 20);   // capacidad estimada: no tiene que crecer
            foreach (string linea in lineas)
            {
                informe.Append(linea).Append('\n');
            }
            return informe.ToString().Length;
        });

        Console.WriteLine($"+=            {concatenar.tiempo.TotalMicroseconds,10:F0} µs · {concatenar.bytes,12:N0} bytes");
        Console.WriteLine($"StringBuilder {builder.tiempo.TotalMicroseconds,10:F0} µs · {builder.bytes,12:N0} bytes");
        Console.WriteLine("(Para unas pocas piezas, una interpolación $\"...\" es lo mejor: el compilador ya usa un builder.)");
    }

    // Paso 3: List<T> duplica su array interno al llenarse. Con capacidad inicial se ahorran las copias.
    private static void Paso3CapacidadDeLasListas()
    {
        Console.WriteLine("\n--- Paso 3: capacidad de las listas ---");
        List<int> lista = [];
        List<int> capacidades = [];
        for (int i = 0; i < 100; i++)
        {
            if (capacidades.Count == 0 || capacidades[^1] != lista.Capacity)
            {
                capacidades.Add(lista.Capacity);
            }
            lista.Add(i);
        }
        Console.WriteLine($"Capacidades por las que pasa una lista de 100: {string.Join(" → ", capacidades)}");
        Console.WriteLine("Cada salto reserva un array nuevo y copia el anterior. new List<int>(100) reserva una vez.");
    }

    // Paso 4: medición ORIENTATIVA de las dos versiones de NormalizarMatricula. La fiable es la del benchmark.
    private static void Paso4RegexFrenteASpans()
    {
        Console.WriteLine("\n--- Paso 4: regex frente a spans (orientativo) ---");
        (TimeSpan tiempo, long bytes) regex = Medir(() =>
        {
            int total = 0;
            for (int i = 0; i < Repeticiones; i++)
            {
                total += Patrones.NormalizarMatriculaConRegex("1234-bcd")!.Length;
            }
            return total;
        });
        (TimeSpan tiempo, long bytes) spans = Medir(() =>
        {
            int total = 0;
            for (int i = 0; i < Repeticiones; i++)
            {
                total += Patrones.NormalizarMatricula("1234-bcd")!.Length;
            }
            return total;
        });

        Console.WriteLine($"Regex: {regex.tiempo.TotalNanoseconds / Repeticiones,6:F0} ns y {regex.bytes / Repeticiones,4} bytes por llamada");
        Console.WriteLine($"Spans: {spans.tiempo.TotalNanoseconds / Repeticiones,6:F0} ns y {spans.bytes / Repeticiones,4} bytes por llamada");
        Console.WriteLine("Medición fiable: dotnet run -c Release --project benchmarks/AutoShop.Benchmarks -- --filter '*'");
    }

    // Ejecuta una vez para calentar y otra midiendo tiempo y bytes reservados en este hilo.
    private static (TimeSpan Tiempo, long Bytes) Medir(Func<int> trabajo)
    {
        _ = trabajo();
        long bytesAntes = GC.GetAllocatedBytesForCurrentThread();
        long inicio = Stopwatch.GetTimestamp();
        _ = trabajo();
        TimeSpan tiempo = Stopwatch.GetElapsedTime(inicio);
        return (tiempo, GC.GetAllocatedBytesForCurrentThread() - bytesAntes);
    }
}
