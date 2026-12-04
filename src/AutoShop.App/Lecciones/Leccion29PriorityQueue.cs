using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 29 del curso · PriorityQueue<TElement, TPriority> (.NET 6)
// https://www.netmentor.es/entrada/priorityqueue-csharp
//
// Una cola donde sale primero el de MENOR prioridad (un "min-heap"), no el primero que llegó.
//   Enqueue(elemento, prioridad)  O(log n)     Dequeue()  O(log n)     Peek()  O(1)
//
// En el proyecto:
//   TriajeTaller   urgencias del taller: prioridad (Urgencia, Turno) para desempatar por llegada
//
// Correcciones al artículo:
//   - "Con la misma prioridad salen en orden inverso": NO. Salen en un orden NO definido (paso 2).
//   - Dequeue no devuelve "el último ítem": devuelve el de prioridad más baja (el mismo que Peek).
//   - Desde .NET 9 hay Remove(elemento, ...), no solo Clear (TriajeTaller.Reclasificar).
// ============================================================================
public static class Leccion29PriorityQueue
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 29 · PriorityQueue ===");

        Paso1Triaje();
        Paso2EmpatesSinOrden();
        Paso3PorDentro();
        Paso4MaximoYTopN();
    }

    // Paso 1: el triaje del taller.
    private static void Paso1Triaje()
    {
        Console.WriteLine("\n--- Paso 1: TriajeTaller ---");
        TriajeTaller triaje = new();
        Coche aceite = new("Toyota", "Yaris", 175m, 4, 116m, "Híbrido", "Delantera");
        Coche sinFrenos = new("Ford", "Focus", 200m, 4, 125m, "Gasolina", "Delantera");
        Moto pinchazo = new("Yamaha", "NMAX", 110m, 2, 12m, "Gasolina", 125);
        Coche ruido = new("Kia", "Ceed", 195m, 4, 140m, "Gasolina", "Delantera");
        Camion grua = new("Iveco", "Daily", 120m, 180m, "Diésel", 3500m, 2);

        triaje.Registrar(aceite, Urgencia.Baja);
        triaje.Registrar(ruido, Urgencia.Normal);
        triaje.Registrar(pinchazo, Urgencia.Alta);
        triaje.Registrar(sinFrenos, Urgencia.Critica);
        triaje.Registrar(grua, Urgencia.Alta);          // misma urgencia que la moto, pero llegó después
        Console.WriteLine($"Orden de atención: {string.Join(" → ", triaje.VerEnOrden().Select(x => $"{x.Vehiculo.Marca} ({x.Urgencia}, turno {x.Turno})"))}");

        // El ruido del Kia resulta ser la dirección: se reclasifica (Remove + Enqueue, .NET 9).
        triaje.Reclasificar(ruido, Urgencia.Critica);
        Console.WriteLine($"Tras reclasificar el Kia a Critica: {string.Join(" → ", triaje.VerEnOrden().Select(x => x.Vehiculo.Marca))}");
        // Critica con turno 1 (Kia) va DELANTE de Critica con turno 3 (Ford): conserva su antigüedad.

        // EnqueueDequeue en la cola del artículo: primero encola, luego saca el menor.
        // Si lo que entra es más urgente que todo lo que hay, sale él mismo, al instante.
        PriorityQueue<string, int> marcas = new([("Opel", 2), ("BMW", 3)]);
        Console.WriteLine($"EnqueueDequeue(\"Mazda\", 3) → {marcas.EnqueueDequeue("Mazda", 3)} · EnqueueDequeue(\"Seat\", 0) → {marcas.EnqueueDequeue("Seat", 0)} (ni llega a entrar)");
        // DequeueEnqueue (.NET 8) hace lo contrario: saca primero y luego encola.

        while (triaje.TryAtender(out VehiculoMotorizado? vehiculo, out Urgencia urgencia))
        {
            Console.Write($"[{urgencia}] {vehiculo.Marca}  ");
        }
        Console.WriteLine();
    }

    // Paso 2: los empates. La nota del artículo dice "orden inverso"; en realidad no hay orden.
    private static void Paso2EmpatesSinOrden()
    {
        Console.WriteLine("\n--- Paso 2: empates de prioridad ---");
        string[] llegada = ["A", "B", "C", "D", "E", "F", "G", "H"];

        PriorityQueue<string, int> soloUrgencia = new();
        foreach (string coche in llegada)
        {
            soloUrgencia.Enqueue(coche, 1);   // todos con la misma prioridad
        }
        Console.WriteLine($"Llegan:               {string.Join(" ", llegada)}");
        Console.WriteLine($"Salen (misma prior.): {string.Join(" ", Vaciar(soloUrgencia))}   ← ni en orden ni al revés");

        PriorityQueue<string, (int, int)> conTurno = new();
        for (int i = 0; i < llegada.Length; i++)
        {
            conTurno.Enqueue(llegada[i], (1, i));   // desempate por turno: lo que hace TriajeTaller
        }
        Console.WriteLine($"Salen (con turno):    {string.Join(" ", Vaciar(conTurno))}");

        static IEnumerable<string> Vaciar<TPrioridad>(PriorityQueue<string, TPrioridad> cola)
        {
            while (cola.TryDequeue(out string? e, out _))
            {
                yield return e;
            }
        }
    }

    // Paso 3: por dentro es un montículo (heap) guardado en un array.
    private static void Paso3PorDentro()
    {
        Console.WriteLine("\n--- Paso 3: por dentro (montículo en un array) ---");
        PriorityQueue<string, int> cola = new();
        foreach ((string e, int p) in new[] { ("E", 5), ("B", 2), ("D", 4), ("A", 1), ("C", 3) })
        {
            cola.Enqueue(e, p);
        }

        // UnorderedItems enseña el array interno tal cual. Solo se cumple que cada "padre" es menor que sus
        // "hijos"; no está ordenado. Por eso Peek es O(1) (la raíz) y Dequeue O(log n) (reordenar una rama).
        Console.WriteLine($"Array interno (UnorderedItems): {string.Join(" ", cola.UnorderedItems.Select(x => $"{x.Element}{x.Priority}"))}");
        Console.WriteLine("  .NET usa un montículo de 4 hijos por nodo (cuaternario): el padre del índice i es (i - 1) / 4.");
        // Comparado con mantener una lista ordenada (Catalogo, lección 27): insertar allí es O(n) por el
        // desplazamiento; aquí O(log n). A cambio, aquí no se puede recorrer en orden sin vaciarla.
    }

    // Paso 4: de mayor a menor y "los N mayores".
    private static void Paso4MaximoYTopN()
    {
        Console.WriteLine("\n--- Paso 4: max-heap y top N ---");
        // Por defecto sale la MENOR prioridad. Para la mayor, se invierte el comparador.
        PriorityQueue<string, decimal> porPotencia = new(Comparer<decimal>.Create((a, b) => b.CompareTo(a)));
        porPotencia.EnqueueRange([("Golf GTI", 245m), ("Clio", 90m), ("Model 3", 283m), ("Ibiza", 95m)]);
        Console.WriteLine($"Comparador invertido → sale primero el más potente: {porPotencia.Dequeue()}");

        // Los 3 vehículos más rápidos de 10.000 sin ordenarlos todos: un montículo de tamaño 3.
        // Se guarda el MENOR de los 3 arriba; si llega uno más rápido, sustituye a ese (DequeueEnqueue).
        Random azar = new(29);
        decimal[] velocidades = [.. Enumerable.Range(0, 10_000).Select(_ => azar.Next(10_000, 32_000) / 100m)];
        PriorityQueue<decimal, decimal> top = new();
        foreach (decimal v in velocidades)
        {
            if (top.Count < 3)
            {
                top.Enqueue(v, v);
            }
            else if (v > top.Peek())
            {
                top.DequeueEnqueue(v, v);
            }
        }
        Console.WriteLine($"Top 3 velocidades: {string.Join(", ", top.UnorderedItems.Select(x => x.Element).OrderDescending())} " +
                          $"(igual que ordenar todo: {velocidades.OrderDescending().Take(3).SequenceEqual(top.UnorderedItems.Select(x => x.Element).OrderDescending())})");
        // Ordenar todo: O(n log n). Montículo de k: O(n log k). Con k = 3 es casi lineal.
    }
}

// ============================================================================
// Laboratorio de errores (lección 29)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS7036: Enqueue necesita elemento Y prioridad ---
// internal static class LabPrioridad1
// {
//     public static void Probar(PriorityQueue<string, int> cola) => cola.Enqueue("Opel");
// }

// --- 2 · CS1503: la prioridad es del tipo declarado ---
// internal static class LabPrioridad2
// {
//     public static void Probar(PriorityQueue<string, int> cola) => cola.Enqueue("Opel", "alta");
// }

// --- 3 · CS0021: tampoco tiene indexador ---
// internal static class LabPrioridad3
// {
//     public static string Probar(PriorityQueue<string, int> cola) => cola[0];
// }

// --- 4 · CS1579: no se puede recorrer con foreach (no es IEnumerable) ---
// internal static class LabPrioridad4
// {
//     public static void Probar(PriorityQueue<string, int> cola) { foreach (string s in cola) { } }
// }
// Por qué: recorrerla "en orden" exigiría vaciarla. Para ver lo que hay: cola.UnorderedItems (sin orden).
