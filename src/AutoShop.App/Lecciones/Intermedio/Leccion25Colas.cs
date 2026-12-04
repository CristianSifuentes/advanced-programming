using System.Collections.Concurrent;
using System.Diagnostics;
using AutoShop.Store;
using AutoShop.Store.Colecciones;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 25 del curso · Colas (Queue<T>)
// https://www.netmentor.es/entrada/colas-csharp
//
// FIFO: el primero que entra es el primero que sale. Tres operaciones:
//   Enqueue(x)  añade al final         Dequeue()  saca el primero        Peek()  mira el primero
// Todas O(1). Y sus versiones seguras: TryDequeue / TryPeek (sin excepción si está vacía).
//
// En el proyecto:
//   ColaTaller                 vehículos esperando turno (encapsula un Queue<VehiculoMotorizado>)
//   Colecciones/ColaCircular   el "Dequeue sobre un array" de la entrevista del artículo: cómo es por dentro
// ============================================================================
public static class Leccion25Colas
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 25 · Colas ===");

        Paso1ElTaller();
        Paso2RecorrerNoEsSacar();
        Paso3PorDentro();
        Paso4PorQueNoUnaLista();
        Paso5VariosHilos();
    }

    // Paso 1: la cola del taller. Llegan en un orden y se atienden en ese mismo orden.
    private static void Paso1ElTaller()
    {
        Console.WriteLine("\n--- Paso 1: la cola del taller ---");
        ColaTaller taller = new(plazasDeEspera: 3);
        Coche golf = new("Volkswagen", "Golf", 210m, 4, 150m, "Diésel", "Delantera");
        Moto vespa = new("Vespa", "GTS", 125m, 2, 23m, "Gasolina", 278);
        Coche clio = new("Renault", "Clio", 180m, 4, 90m, "Gasolina", "Delantera");

        foreach (VehiculoMotorizado v in new VehiculoMotorizado[] { golf, vespa, golf, clio, new Coche("Fiat", "500", 160m, 4, 70m, "Gasolina", "Delantera") })
        {
            Resultado<int> r = taller.Llegar(v);
            Console.WriteLine($"  Llega {v.Marca,-10} → {(r.Exito ? $"posición {r.Valor}" : r.Errores[0])}");
        }

        // Peek: mirar sin sacar. La cola sigue igual.
        if (taller.TryVerSiguiente(out VehiculoMotorizado? siguiente))
        {
            Console.WriteLine($"Siguiente (Peek): {siguiente.Marca} · siguen en espera: {taller.EnEspera}");
        }

        // Dequeue en bucle: el patrón "vaciar la cola". Sale en el MISMO orden en que llegó.
        while (taller.TryAtenderSiguiente(out VehiculoMotorizado? atendido))
        {
            Console.WriteLine($"  → atendido {atendido.Marca} · quedan {taller.EnEspera}");
        }

        // Con la cola vacía, Dequeue() lanzaría InvalidOperationException; TryDequeue devuelve false.
        Console.WriteLine($"¿Atender con la cola vacía? {taller.TryAtenderSiguiente(out _)}");
        Queue<string> vacia = new();
        try
        {
            vacia.Dequeue();
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"Queue.Dequeue() vacía → InvalidOperationException: {ex.Message}");
        }
    }

    // Paso 2: foreach NO saca elementos. Y no se puede modificar la cola mientras se recorre.
    private static void Paso2RecorrerNoEsSacar()
    {
        Console.WriteLine("\n--- Paso 2: recorrer no es sacar ---");
        Queue<string> marcas = new(["Audi", "Opel", "BMW"]);   // constructor con una colección inicial

        foreach (string marca in marcas)
        {
            Console.Write($"{marca} ");
        }
        Console.WriteLine($"→ tras el foreach siguen {marcas.Count}");

        // Sacar dentro del foreach rompe el recorrido: la cola guarda una "versión" y el enumerador la vigila.
        try
        {
            foreach (string marca in marcas)
            {
                marcas.Dequeue();
            }
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"Dequeue dentro del foreach → {ex.Message}");
        }

        // Lo correcto para procesar y vaciar: while + TryDequeue.
        // (Audi ya salió: el primer Dequeue funcionó; lo que falla es el SIGUIENTE paso del foreach.)
        while (marcas.TryDequeue(out string? marca))
        {
            Console.Write($"[{marca}] ");
        }
        Console.WriteLine($"→ ahora quedan {marcas.Count}");

        // Peek devuelve EL MISMO objeto (si es una clase): cambiarlo cambia lo que hay en la cola.
        Queue<Coche> coches = new();
        coches.Enqueue(new Coche("Seat", "Ibiza", 190m, 4, 95m, "Gasolina", "Delantera"));
        coches.Peek().VelocidadActual = 50m;
        Console.WriteLine($"Peek().VelocidadActual = 50 → en la cola: {coches.Dequeue().VelocidadActual} (lección 23: referencia)");
    }

    // Paso 3: la cola por dentro, con ColaCircular<T>.
    private static void Paso3PorDentro()
    {
        Console.WriteLine("\n--- Paso 3: por dentro (buffer circular) ---");
        ColaCircular<string> cola = new(capacidadInicial: 4);
        foreach (string m in new[] { "A", "B", "C" })
        {
            cola.Enqueue(m);
        }
        Mostrar("Enqueue A, B, C");

        cola.Dequeue();
        cola.Dequeue();
        Mostrar("Dequeue ×2      ");   // la cabeza avanza; nada se mueve en el array

        cola.Enqueue("D");
        cola.Enqueue("E");             // E se escribe en la casilla 0: da la vuelta
        Mostrar("Enqueue D, E    ");

        cola.Enqueue("F");
        cola.Enqueue("G");             // lleno → crece al doble y se "desenrolla"
        Mostrar("Enqueue F, G    ");

        void Mostrar(string paso) =>
            Console.WriteLine($"  {paso} → [{string.Join(", ", cola)}] · cabeza en índice {cola.IndiceCabeza} · capacidad {cola.Capacidad}");
    }

    // Paso 4: "si la vas a usar como lista, usa List<T>"... y al revés: si la usas como cola, no uses List<T>.
    private static void Paso4PorQueNoUnaLista()
    {
        Console.WriteLine("\n--- Paso 4: Queue<T> frente a List<T>.RemoveAt(0) ---");
        const int cantidad = 100_000;

        Stopwatch reloj = Stopwatch.StartNew();
        List<int> lista = new(Enumerable.Range(0, cantidad));
        while (lista.Count > 0)
        {
            lista.RemoveAt(0);         // desplaza TODOS los demás una posición: O(n) cada vez
        }
        double msLista = reloj.Elapsed.TotalMilliseconds;

        reloj.Restart();
        Queue<int> cola = new(Enumerable.Range(0, cantidad));
        while (cola.Count > 0)
        {
            cola.Dequeue();            // solo avanza un índice: O(1)
        }
        double msCola = reloj.Elapsed.TotalMilliseconds;

        Console.WriteLine($"Sacar {cantidad:N0} del principio → List.RemoveAt(0): {msLista:F1} ms · Queue.Dequeue: {msCola:F2} ms");
        // Orientativo. La lista hace del orden de n²/2 = 5.000 millones de copias; la cola, 100.000 pasos.
    }

    // Paso 5: Queue<T> NO es segura con varios hilos a la vez. Para eso, ConcurrentQueue<T>.
    private static void Paso5VariosHilos()
    {
        Console.WriteLine("\n--- Paso 5: varios hilos ---");
        const int avisos = 100_000;

        Queue<int> normal = new();
        try
        {
            Parallel.For(0, avisos, i => normal.Enqueue(i));
            Console.WriteLine($"Queue<T> con varios hilos: esperados {avisos:N0}, hay {normal.Count:N0} (se pierden o se corrompe)");
        }
        catch (Exception ex) when (ex is AggregateException or InvalidOperationException or IndexOutOfRangeException or ArgumentException)
        {
            Console.WriteLine($"Queue<T> con varios hilos → {ex.GetType().Name}: el estado interno se corrompió");
            // El resultado cambia en cada ejecución (a veces faltan elementos, a veces excepción): una
            // "condición de carrera". Dos hilos leen el mismo _final, escriben en la misma casilla y lo avanzan.
        }

        ConcurrentQueue<int> segura = new();
        Parallel.For(0, avisos, i => segura.Enqueue(i));
        Console.WriteLine($"ConcurrentQueue<T>:   esperados {avisos:N0}, hay {segura.Count:N0}");
        // Para productor/consumidor con espera (un hilo mete trabajo, otro lo procesa cuando llega),
        // lo moderno es System.Threading.Channels (Channel<T>): una cola con async/await.
    }
}

// ============================================================================
// Laboratorio de errores (lección 25)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0021: una cola no tiene indexador (no se accede por posición) ---
// internal static class LabColas1
// {
//     public static string Probar(Queue<string> cola) => cola[0];
// }
// Solución: cola.Peek() para el primero; si necesitas posiciones, no es una cola: List<T>.

// --- 2 · CS1061: Queue<T> no tiene Add (es Enqueue) ---
// internal static class LabColas2
// {
//     public static void Probar(Queue<string> cola) => cola.Add("Audi");
// }

// --- 3 · CS1501: Dequeue no recibe "cuál": siempre saca el primero ---
// internal static class LabColas3
// {
//     public static string Probar(Queue<string> cola) => cola.Dequeue("Opel");
// }

// --- 4 · CS1061: ColaTaller no expone la cola interna (encapsulamiento, lección 3) ---
// internal static class LabColas4
// {
//     public static void Probar(ColaTaller taller) => taller.Espera.Clear();
// }
