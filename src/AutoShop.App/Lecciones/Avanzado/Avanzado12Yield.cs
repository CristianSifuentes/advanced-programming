using System.Diagnostics;
using AutoShop.Store;
using AutoShop.Store.Agenda;
using AutoShop.Store.Inspeccion;
using AutoShop.Store.Recursos;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 12 · yield en C#
// https://www.netmentor.es/entrada/yield-programacion
//
// El curso intermedio (lección 19) ya presentó yield: ejecución diferida y validar fuera del iterador. Aquí se
// llevan esas ideas al taller y un paso más allá:
//   AgendaTaller.HuecosLibres            secuencia INFINITA; quien la recorre decide cuántos (Take, First)
//   AgendaTaller.HuecosDelDia            'yield break' para una secuencia vacía (fin de semana)
//   DiarioTaller.LeerAnotaciones         un 'using' dentro del iterador: se libera al cortar (lección 11)
//   Repositorio*.MatriculasAsync         IAsyncEnumerable: yield + await, cada fila en cuanto llega de MySQL
//   ServicioInspeccion.InspeccionarFlotaAsync   consume una secuencia asíncrona y produce otra, sin listas
//
// Matices respecto al artículo:
//   - La ventaja no es solo memoria: es poder PARAR. Con una lista, todo se calcula aunque se use el primero.
//   - Cada recorrido vuelve a ejecutar el iterador. Si es caro o lee de fuera (base de datos, fichero), recorrerlo
//     dos veces es hacer el trabajo dos veces (y quizá con datos distintos).
//   - async + yield (C# 8) es lo que lo hace útil en servidores: procesar resultados mientras siguen llegando.
// ============================================================================
public static class Avanzado12Yield
{
    public static async Task EjecutarAsync()
    {
        Paso1SecuenciaInfinita();
        Paso2CadaRecorridoEjecutaDeNuevo();
        Paso3CortarLiberaElFichero();
        await Paso4SecuenciasAsincronas();
    }

    private static void Paso1SecuenciaInfinita()
    {
        Console.WriteLine("\n--- Paso 1: una secuencia infinita que solo calcula lo que se pide ---");
        AgendaTaller agenda = new();
        DateTime viernesTarde = new(2026, 5, 8, 16, 30, 0);
        agenda.Reservar(new DateTime(2026, 5, 11, 8, 0, 0));

        foreach (DateTime hueco in agenda.HuecosLibres(viernesTarde, TimeSpan.FromHours(1)).Take(3))
        {
            Console.WriteLine($"  {hueco:dddd dd/MM HH:mm}");   // el fin de semana no aparece; el lunes 8:00 está reservado
        }
        Console.WriteLine("agenda.HuecosLibres(...).ToList() no terminaría nunca: siempre hay un día siguiente.");
    }

    private static void Paso2CadaRecorridoEjecutaDeNuevo()
    {
        Console.WriteLine("\n--- Paso 2: cada recorrido ejecuta otra vez ---");
        AgendaTaller agenda = new();
        IEnumerable<DateTime> lunes = agenda.HuecosDelDia(new DateOnly(2026, 5, 11), TimeSpan.FromHours(1));

        Console.WriteLine($"Huecos del lunes: {lunes.Count()}");
        agenda.Reservar(new DateTime(2026, 5, 11, 10, 0, 0));
        Console.WriteLine($"La MISMA variable tras una reserva: {lunes.Count()} (no es una lista: es la receta)");
        List<DateTime> foto = [.. lunes];
        agenda.Reservar(new DateTime(2026, 5, 11, 11, 0, 0));
        Console.WriteLine($"Materializada con [.. lunes] antes de otra reserva: {foto.Count} · recalculada: {lunes.Count()}");
    }

    private static void Paso3CortarLiberaElFichero()
    {
        Console.WriteLine("\n--- Paso 3: cortar el recorrido ejecuta el finally del iterador ---");
        string ruta = Path.Combine(Path.GetTempPath(), $"diario-{Guid.NewGuid():N}.log");
        try
        {
            using (DiarioTaller diario = DiarioTaller.AbrirFichero(ruta))
            {
                for (int i = 1; i <= 1_000; i++)
                {
                    diario.Anotar($"Anotación {i}");
                }
            }

            string primera = DiarioTaller.LeerAnotaciones(ruta).First();   // lee UNA línea de mil
            Console.WriteLine($"Primera: {primera}");
            using FileStream exclusivo = new(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            Console.WriteLine("El fichero se puede abrir en exclusiva: First() liberó el enumerador y el 'using' del iterador lo cerró.");
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    private static async Task Paso4SecuenciasAsincronas()
    {
        Console.WriteLine("\n--- Paso 4: secuencias asíncronas (await foreach) ---");
        RepositorioVehiculosEnMemoria repositorio = new();
        foreach (string matricula in new[] { "3333 BCD", "1111 BCD", "2222 BCD" })
        {
            repositorio.Registrar(matricula, new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));
        }
        ServicioInspeccion servicio = new(repositorio, new NotificadorSilencioso(), TimeProvider.System);

        long inicio = Stopwatch.GetTimestamp();
        await foreach (Resultado<InformeInspeccion> resultado in servicio.InspeccionarFlotaAsync(
            ConRetraso(repositorio.MatriculasAsync()), new Inspector(ReglasInspeccion.Basicas), "flota@example.com"))
        {
            // Cada informe aparece en cuanto está, no al final de todos.
            Console.WriteLine($"  {Stopwatch.GetElapsedTime(inicio).TotalMilliseconds,4:F0} ms · {resultado.Match(i => $"{i.Matricula} inspeccionado", e => e[0])}");
        }
    }

    // Simula que cada matrícula tarda en llegar (como filas de una consulta grande).
    private static async IAsyncEnumerable<string> ConRetraso(IAsyncEnumerable<string> origen)
    {
        await foreach (string elemento in origen)
        {
            await Task.Delay(100);
            yield return elemento;
        }
    }

    private sealed class NotificadorSilencioso : INotificador
    {
        public Task EnviarAsync(string destinatario, string mensaje, CancellationToken cancelacion = default) => Task.CompletedTask;
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 12) · los del curso intermedio (CS1624, CS1626...) no se repiten
// ============================================================================

// --- 1 · CS1621: no hay yield dentro de una lambda ni de un método anónimo (sí en una función local) ---
// Func<IEnumerable<int>> f = () => { yield return 1; };

// --- 2 · CS1622: en un iterador no se puede 'return valor'; se termina con 'yield break' ---
// static IEnumerable<int> N() { yield return 1; return null; }

// --- 3 · CS1625: no se puede hacer yield dentro de un finally ---
// static IEnumerable<int> N() { try { } finally { yield return 1; } }

// --- 4 · CS8415: 'await foreach' sobre algo que no es IAsyncEnumerable (una List) ---
// await foreach (int i in new List<int> { 1 }) { }

// --- 5 · CS8425 (aviso, aquí error): un iterador asíncrono con CancellationToken sin [EnumeratorCancellation] ---
// static async IAsyncEnumerable<int> Numeros(CancellationToken ct = default) { await Task.Yield(); yield return 1; }
// Sin el atributo, el token de WithCancellation(...) NO llega al parámetro: cancelar no haría nada.
