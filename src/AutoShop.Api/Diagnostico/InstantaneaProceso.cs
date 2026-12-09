using System.Diagnostics;

namespace AutoShop.Api.Diagnostico;

// ============================================================================
// Avanzado 24 · Qué hace la CPU con código síncrono y asíncrono.
// https://www.netmentor.es/entrada/what-happens-CPU-sync-async
//
// Una foto del proceso: tiempo de CPU acumulado, hilos (del proceso y del pool), memoria y recolecciones. Dos fotos
// restadas dicen qué costó una carga: si 200 peticiones tardaron 3 s pero gastaron 40 ms de CPU, el servidor no
// estaba "ocupado": estaba ESPERANDO. Eso es lo que el artículo explica y lo que aquí se mide.
// ============================================================================
public sealed record InstantaneaProceso(TimeSpan Cpu, int HilosProceso, int HilosPool, long MemoriaBytes, int Recolecciones)
{
    public static InstantaneaProceso Tomar()
    {
        using Process proceso = Process.GetCurrentProcess();
        return new InstantaneaProceso(
            proceso.TotalProcessorTime,              // suma de todos los núcleos: con 8 ocupados, 8 s de CPU por segundo real
            proceso.Threads.Count,                   // hilos del sistema operativo: pool, GC, JIT, Kestrel...
            ThreadPool.ThreadCount,
            Environment.WorkingSet,
            GC.CollectionCount(0));
    }

    // CPU usada entre dos fotos, como % de UN núcleo (lo que muestra 'top': 200 % = dos núcleos llenos).
    public double PorcentajeCpuDesde(InstantaneaProceso anterior, TimeSpan transcurrido)
    {
        ArgumentNullException.ThrowIfNull(anterior);
        return transcurrido <= TimeSpan.Zero ? 0 : (Cpu - anterior.Cpu) / transcurrido * 100;
    }
}
