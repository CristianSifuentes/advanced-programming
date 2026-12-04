using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 27 del curso · Listas (List<T>)
// https://www.netmentor.es/entrada/listas-csharp
//
// List<T> = un array que crece solo. Por índice, ordenable, con búsquedas.
//   Add / AddRange       al final                O(1) amortizado
//   Insert / RemoveAt    en cualquier posición   O(n): desplaza lo que hay detrás
//   lista[i]             leer o escribir         O(1)
//   Contains / Find      buscar recorriendo      O(n)      BinarySearch (si está ordenada)  O(log n)
//
// En el proyecto:
//   Catalogo             List<Oferta> siempre ordenada con BinarySearch + Insert
//   ComparadorPorPrecio  IComparer<Oferta> (la interfaz que el artículo deja para otro post)
//   OrdenTrabajo         Insert / RemoveAt / FindIndex (lección 26)
//
// Correcciones al artículo:
//   - "Convertirla a IList<T>" NO la hace inmutable: IList<T> tiene Add, Remove e indexador con set.
//   - Ni siquiera IReadOnlyList<T> la protege: es la misma lista y un cast la recupera. Lo que protege
//     es AsReadOnly() (un envoltorio). Ver paso 3.
//   - RemoveAll(predicado) quita los que cumplen una condición; para quitar todos, Clear().
//   - Lo habitual desde otra colección es .ToList() (no .ToArray(), que da un array).
// ============================================================================
public static class Leccion27Listas
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 27 · Listas ===");

        Paso1CatalogoOrdenado();
        Paso2CapacidadYCrecimiento();
        Paso3SoloLecturaDeVerdad();
        Paso4BorrarRecorriendo();
        Paso5SortNoEsEstable();
        Paso6SortedList();
    }

    // Paso 1: el catálogo del concesionario, siempre ordenado por precio.
    private static void Paso1CatalogoOrdenado()
    {
        Console.WriteLine("\n--- Paso 1: Catalogo (List<T> ordenada con BinarySearch) ---");
        Catalogo catalogo = new();
        (VehiculoMotorizado, decimal)[] entradas =
        [
            (new Coche("BMW", "Serie 3", 250m, 4, 184m, "Gasolina", "Trasera"), 42_000m),
            (new Moto("Honda", "CB500F", 190m, 2, 47m, "Gasolina", 471), 6_800m),
            (new Coche("Dacia", "Sandero", 175m, 4, 90m, "Gasolina", "Delantera"), 13_500m),
            (new Coche("Audi", "A3", 230m, 4, 150m, "Diésel", "Delantera"), 31_000m),
            (new Moto("BMW", "R 1300 GS", 220m, 2, 145m, "Gasolina", 1300), 21_500m),
        ];

        foreach ((VehiculoMotorizado vehiculo, decimal precio) in entradas)
        {
            int posicion = catalogo.Publicar(new Oferta(vehiculo, precio));
            Console.WriteLine($"  Publicar {$"{vehiculo.Marca} {vehiculo.Modelo}",-16} {precio,7:N0} € → entra en la posición {posicion}");
        }

        Console.WriteLine($"Catálogo: {string.Join(" · ", catalogo.Ofertas)}");
        Console.WriteLine($"catalogo[0] (la más barata): {catalogo[0]}");
        Console.WriteLine($"Las 2 más baratas (GetRange): {string.Join(", ", catalogo.MasBaratas(2))}");
        Console.WriteLine($"La BMW más barata (Find): {catalogo.MasBarataDe("bmw")} · ¿alguna de Seat? {catalogo.MasBarataDe("Seat")?.ToString() ?? "no"}");

        int retiradas = catalogo.RetirarSi(o => o.Precio > 30_000m);
        Console.WriteLine($"RetirarSi(precio > 30.000) → retiró {retiradas}, quedan {catalogo.Count}");
    }

    // Paso 2: Count no es Capacity. La lista reserva sitio de más y, al llenarse, crece al doble.
    private static void Paso2CapacidadYCrecimiento()
    {
        Console.WriteLine("\n--- Paso 2: Count, Capacity y crecimiento ---");
        List<int> kilometros = [];
        int capacidadAnterior = -1;
        for (int i = 0; i < 20; i++)
        {
            kilometros.Add(i);
            if (kilometros.Capacity != capacidadAnterior)
            {
                Console.WriteLine($"  Count {kilometros.Count,2} → Capacity {kilometros.Capacity,2}{(capacidadAnterior > 0 ? " (nuevo array del doble y copia de todo)" : "")}");
                capacidadAnterior = kilometros.Capacity;
            }
        }

        // Si se sabe cuántos habrá, se reserva de una vez: un único array, cero copias.
        const int cantidad = 100_000;
        long antes = GC.GetAllocatedBytesForCurrentThread();
        List<int> sinCapacidad = [];
        for (int i = 0; i < cantidad; i++)
        {
            sinCapacidad.Add(i);
        }
        long bytesSin = GC.GetAllocatedBytesForCurrentThread() - antes;

        antes = GC.GetAllocatedBytesForCurrentThread();
        List<int> conCapacidad = new(cantidad);
        for (int i = 0; i < cantidad; i++)
        {
            conCapacidad.Add(i);
        }
        long bytesCon = GC.GetAllocatedBytesForCurrentThread() - antes;
        Console.WriteLine($"{cantidad:N0} Add → sin capacidad inicial: {bytesSin:N0} bytes · con new(cantidad): {bytesCon:N0} bytes");
        // Sin capacidad: arrays de 4, 8, 16... 131.072 elementos; todos menos el último se tiran (basura para el GC).
    }

    // Paso 3: ¿cómo se entrega una lista para que NO la modifiquen?
    private static void Paso3SoloLecturaDeVerdad()
    {
        Console.WriteLine("\n--- Paso 3: solo lectura de verdad ---");
        List<string> marcas = ["Audi", "Opel"];

        IList<string> comoIList = marcas;
        comoIList.Add("BMW");           // ✅ compila y modifica la lista original
        Console.WriteLine($"IList<T>.Add → la original tiene {marcas.Count}: IList NO es de solo lectura");

        IReadOnlyList<string> comoSoloLectura = marcas;
        // comoSoloLectura.Add("Seat"); // ❌ CS1061
        ((List<string>)comoSoloLectura).Add("Seat");   // pero un cast la recupera: es el MISMO objeto
        Console.WriteLine($"IReadOnlyList<T> + cast → la original tiene {marcas.Count}: solo protege del código honrado");

        IReadOnlyList<string> envuelta = marcas.AsReadOnly();
        Console.WriteLine($"AsReadOnly() → tipo real {envuelta.GetType().Name}, ¿es List<string>? {envuelta is List<string>}");
        // Ojo: es una VISTA, no una copia: si la lista original cambia, la vista lo ve.
        marcas.Add("Kia");
        Console.WriteLine($"Tras marcas.Add(\"Kia\"), la vista tiene {envuelta.Count}. Para una foto fija: ToList() o ToImmutableList()");
    }

    // Paso 4: borrar mientras se recorre.
    private static void Paso4BorrarRecorriendo()
    {
        Console.WriteLine("\n--- Paso 4: borrar mientras se recorre ---");
        List<decimal> precios = [9_000m, 12_000m, 15_000m, 8_000m, 20_000m];

        // a) foreach + Remove → InvalidOperationException (como en Queue y Stack).
        try
        {
            foreach (decimal p in precios)
            {
                if (p > 10_000m)
                {
                    precios.Remove(p);
                }
            }
        }
        catch (InvalidOperationException)
        {
            Console.WriteLine("foreach + Remove → InvalidOperationException (Collection was modified)");
        }

        // b) for hacia DELANTE + RemoveAt → se salta elementos: al borrar el i, el siguiente pasa a ser el i.
        precios = [9_000m, 12_000m, 15_000m, 8_000m, 20_000m];
        for (int i = 0; i < precios.Count; i++)
        {
            if (precios[i] > 10_000m)
            {
                precios.RemoveAt(i);
            }
        }
        Console.WriteLine($"for hacia delante: [{string.Join(", ", precios)}] ← el 15.000 se salvó por error");

        // c) Bien: RemoveAll (una pasada, O(n)) o un for hacia ATRÁS.
        precios = [9_000m, 12_000m, 15_000m, 8_000m, 20_000m];
        precios.RemoveAll(p => p > 10_000m);
        Console.WriteLine($"RemoveAll:         [{string.Join(", ", precios)}]");
    }

    // Paso 5: List<T>.Sort NO es estable. LINQ OrderBy sí.
    private static void Paso5SortNoEsEstable()
    {
        Console.WriteLine("\n--- Paso 5: Sort no es estable ---");
        // 40 ofertas en orden de llegada (Llegada 0..39), con solo 3 precios distintos.
        List<(int Llegada, decimal Precio)> ofertas = [.. Enumerable.Range(0, 40).Select(i => (i, (decimal)(i * 7 % 3) * 1000m))];

        List<(int Llegada, decimal Precio)> conSort = [.. ofertas];
        conSort.Sort((a, b) => a.Precio.CompareTo(b.Precio));
        List<(int Llegada, decimal Precio)> conOrderBy = [.. ofertas.OrderBy(o => o.Precio)];

        Console.WriteLine($"Sort:    ¿se respeta el orden de llegada entre iguales? {RespetaLlegada(conSort)}");
        Console.WriteLine($"OrderBy: ¿se respeta el orden de llegada entre iguales? {RespetaLlegada(conOrderBy)}");
        // Sort usa introsort (in situ, sin memoria extra) y puede cambiar el orden de los iguales.
        // OrderBy copia y ordena de forma estable. Si el desempate importa, se dice en el comparador:
        //   conSort.Sort((a, b) => a.Precio != b.Precio ? a.Precio.CompareTo(b.Precio) : a.Llegada.CompareTo(b.Llegada));

        static bool RespetaLlegada(List<(int Llegada, decimal Precio)> lista) =>
            lista.Zip(lista.Skip(1)).All(par => par.First.Precio != par.Second.Precio || par.First.Llegada < par.Second.Llegada);
    }

    // Paso 6: SortedList<TKey, TValue>, la mención del artículo.
    private static void Paso6SortedList()
    {
        Console.WriteLine("\n--- Paso 6: SortedList ---");
        // Pese al nombre, es un DICCIONARIO ordenado por clave (por dentro, dos arrays: claves y valores).
        SortedList<int, string> porAnio = new()
        {
            { 2019, "Opel Corsa" },
            { 2015, "Audi A3" },
            { 2022, "Kia Niro" },
        };
        Console.WriteLine($"Por año: {string.Join(", ", porAnio.Select(kv => $"{kv.Key} {kv.Value}"))}");
        Console.WriteLine($"Por posición también: Keys[0] = {porAnio.Keys[0]}, IndexOfKey(2022) = {porAnio.IndexOfKey(2022)}");
        // Insertar es O(n) (desplaza, como Insert de una lista). SortedDictionary (un árbol) inserta en
        // O(log n) pero no tiene acceso por posición. Claves repetidas → ArgumentException en los dos.
        try
        {
            porAnio.Add(2015, "Seat León");
        }
        catch (ArgumentException)
        {
            Console.WriteLine("Add(2015, ...) con la clave repetida → ArgumentException (no es una lista: no admite duplicados)");
        }
    }
}

// ============================================================================
// Laboratorio de errores (lección 27)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS1061: IReadOnlyList<T> no tiene Add ---
// internal static class LabListas1
// {
//     public static void Probar(Catalogo catalogo) => catalogo.Ofertas.Add(null!);
// }

// --- 2 · CS0200: su indexador es de solo lectura ---
// internal static class LabListas2
// {
//     public static void Probar(IReadOnlyList<string> marcas) => marcas[0] = "Seat";
// }

// --- 3 · CS7036: RemoveAll necesita un predicado (para vaciar: Clear) ---
// internal static class LabListas3
// {
//     public static int Probar(List<string> marcas) => marcas.RemoveAll();
// }

// --- 4 · CS1503: BinarySearch con un comparador de otro tipo ---
// internal static class LabListas4
// {
//     public static int Probar(List<string> marcas) => marcas.BinarySearch("Audi", ComparadorPorPrecio.Instancia);
// }
