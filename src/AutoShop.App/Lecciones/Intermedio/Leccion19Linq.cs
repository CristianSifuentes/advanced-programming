using AutoShop.Store;
using AutoShop.Store.Extensions;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 19 del curso · LINQ (Language Integrated Query)
// https://www.netmentor.es/entrada/linq-csharp
//
// LINQ = métodos de extensión (lección 9) sobre IEnumerable<T> + lambdas (Func<T, ...>).
// Las dos sintaxis del artículo compilan a LO MISMO:
//   from v in flota where v.VelocidadMaxima > 200 select v.Marca
//   flota.Where(v => v.VelocidadMaxima > 200).Select(v => v.Marca)
// ============================================================================
public static class Leccion19Linq
{
    private static List<VehiculoMotorizado> CrearFlota() =>
    [
        new Moto("Ducati", "Panigale V4", 300m, 2, 215m, "Gasolina", 1103),
        new Moto("Honda", "CB125R", 100m, 2, 14m, "Gasolina", 125),
        new Moto("Zero", "SR/F", 200m, 2, 110m, "Eléctrico", 1),   // eléctrica: sin cilindrada real (1 por la validación)
        new Coche("BMW", "M3", 250m, 4, 480m, "Gasolina", "Trasera"),
        new Coche("Tesla", "Model 3", 225m, 4, 283m, "Eléctrico", "Total"),
        new Coche("Seat", "Ibiza", 190m, 4, 95m, "Gasolina", "Delantera"),
        new Camion("Volvo", "FH16", 120m, 750m, "Diésel", 18000m, 3),
        new Triciclo("Piaggio", "Ape", 60m, 9m, "Gasolina", "Moto"),
    ];

    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 19 · LINQ ===");
        List<VehiculoMotorizado> flota = CrearFlota();

        Paso1DosSintaxis(flota);
        Paso2EjecucionDiferida(flota);
        Paso3ComoFuncionaForeach(flota);
        Paso4UnElemento(flota);
        Paso5OrdenarAgruparProyectar(flota);
        Paso6OperadorPropio(flota);
    }

    // Paso 1: sintaxis de consulta y sintaxis de métodos.
    private static void Paso1DosSintaxis(List<VehiculoMotorizado> flota)
    {
        Console.WriteLine("\n--- Paso 1: dos sintaxis, el mismo código ---");

        IEnumerable<string> consulta =
            from v in flota
            where v.TipoCombustible == "Eléctrico"
            orderby v.Marca
            select $"{v.Marca} {v.Modelo}";

        IEnumerable<string> metodos = flota
            .Where(v => v.TipoCombustible == "Eléctrico")
            .OrderBy(v => v.Marca)
            .Select(v => $"{v.Marca} {v.Modelo}");

        Console.WriteLine($"Consulta: {string.Join(", ", consulta)}");
        Console.WriteLine($"Métodos:  {string.Join(", ", metodos)}");
        Console.WriteLine($"¿Iguales? {consulta.SequenceEqual(metodos)}");

        // La sintaxis de consulta brilla con 'let' (variables intermedias) y con joins;
        // la de métodos tiene más operadores (Chunk, MaxBy, DistinctBy...). Se pueden mezclar.
        var potentes =
            from v in flota
            let kw = v.PotenciaMotor * 0.7457m
            where kw > 100
            select new { v.Marca, Kw = Math.Round(kw) };
        Console.WriteLine($"Con let: {string.Join(", ", potentes)}");
    }

    // Paso 2: una consulta LINQ es una RECETA, no un resultado.
    private static void Paso2EjecucionDiferida(List<VehiculoMotorizado> original)
    {
        Console.WriteLine("\n--- Paso 2: ejecución diferida (lazy) ---");
        List<VehiculoMotorizado> flota = new(original);   // copia: este paso añade y borra elementos
        int evaluaciones = 0;

        IEnumerable<VehiculoMotorizado> rapidos = flota.Where(v =>
        {
            evaluaciones++;
            return v.VelocidadMaxima >= 250m;
        });
        Console.WriteLine($"Tras definir la consulta: {evaluaciones} evaluaciones (no ha hecho nada)");

        Console.WriteLine($"Count() = {rapidos.Count()} → evaluaciones: {evaluaciones}");
        Console.WriteLine($"Count() otra vez = {rapidos.Count()} → evaluaciones: {evaluaciones} (¡se repite todo!)");

        // La consulta lee la lista AL RECORRERLA: si la lista cambia, el resultado también.
        flota.Add(new Coche("Porsche", "911", 310m, 4, 450m, "Gasolina", "Trasera"));
        Console.WriteLine($"Tras añadir un Porsche, la MISMA consulta da {rapidos.Count()}");

        // ToList() la ejecuta UNA vez y guarda el resultado ("materializar").
        List<VehiculoMotorizado> foto = rapidos.ToList();
        flota.Add(new Moto("BMW", "S1000RR", 300m, 2, 210m, "Gasolina", 999));
        Console.WriteLine($"Foto con ToList(): {foto.Count} · consulta viva: {rapidos.Count()}");

        // Trampa: modificar la lista MIENTRAS se recorre con LINQ (o foreach) lanza una excepción.
        try
        {
            foreach (VehiculoMotorizado v in flota.Where(v => v.Marca == "BMW"))
            {
                flota.Remove(v);
            }
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"Borrar mientras se recorre → {ex.GetType().Name}");
        }
        // Ojo: el primer Remove SÍ se hizo antes de la excepción: la lista queda a medias.
        // Solución: flota.RemoveAll(v => v.Marca == "BMW");  o recorrer una copia (.ToList()).
    }

    // Paso 3: qué hace foreach por debajo (el IEnumerator del artículo).
    private static void Paso3ComoFuncionaForeach(List<VehiculoMotorizado> flota)
    {
        Console.WriteLine("\n--- Paso 3: foreach por dentro ---");
        IEnumerable<VehiculoMotorizado> motos = flota.Filtro(v => v is Moto);

        // Esto es lo que el compilador genera para un foreach:
        using IEnumerator<VehiculoMotorizado> enumerador = motos.GetEnumerator();
        while (enumerador.MoveNext())                 // avanza; false cuando no hay más
        {
            Console.WriteLine($"  Current: {enumerador.Current.Marca}");
        }
        // 'using': el enumerador se libera (Dispose) al final. Un iterador con yield usa Dispose
        // para ejecutar los 'finally' pendientes si el bucle se corta antes de terminar.
    }

    // Paso 4: obtener UN elemento. First, Single, ...OrDefault.
    private static void Paso4UnElemento(List<VehiculoMotorizado> flota)
    {
        Console.WriteLine("\n--- Paso 4: un único elemento ---");

        Console.WriteLine($"First(Eléctrico):          {flota.First(v => v.TipoCombustible == "Eléctrico").Marca}");
        Console.WriteLine($"FirstOrDefault(Hidrógeno): {flota.FirstOrDefault(v => v.TipoCombustible == "Hidrógeno")?.Marca ?? "null"}");
        Console.WriteLine($"Single(Diésel):            {flota.Single(v => v.TipoCombustible == "Diésel").Marca}");

        try
        {
            _ = flota.Single(v => v.TipoCombustible == "Eléctrico");   // hay dos
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"Single con dos coincidencias → {ex.Message}");
        }

        // Matiz al artículo, que propone "Count() == 1 y luego First()":
        //   - Count() recorre TODA la secuencia y First() vuelve a empezar: dos recorridos.
        //   - Single() hace lo mismo en uno, y se detiene en cuanto encuentra la SEGUNDA coincidencia.
        // Regla: Single cuando "más de uno" sería un error de datos; First cuando solo importa el primero.

        // .NET 6+: el "por defecto" se puede elegir.
        VehiculoMotorizado ninguno = new Triciclo("—", "—", 1m, 1m, "—", "—");
        Console.WriteLine($"FirstOrDefault con valor propio: {flota.FirstOrDefault(v => v.Marca == "Lada", ninguno).Marca}");
        Console.WriteLine($"Last: {flota.Last().Marca} · ElementAt(2): {flota.ElementAt(2).Marca}");
    }

    // Paso 5: ordenar, agrupar, proyectar y agregar.
    private static void Paso5OrdenarAgruparProyectar(List<VehiculoMotorizado> flota)
    {
        Console.WriteLine("\n--- Paso 5: ordenar, agrupar, proyectar, agregar ---");

        // OrderBy + ThenBy: un segundo criterio para los empates. (OrderBy dos veces descarta el primero.)
        IEnumerable<string> ordenados = flota
            .OrderBy(v => v.TipoCombustible)
            .ThenByDescending(v => v.VelocidadMaxima)
            .Select(v => $"{v.TipoCombustible}/{v.Marca}");
        Console.WriteLine($"Por combustible y velocidad: {string.Join(", ", ordenados)}");

        // GroupBy (el ejemplo del artículo agrupaba libros por autor).
        foreach (IGrouping<string, VehiculoMotorizado> grupo in flota.GroupBy(v => v.Tipo))
        {
            Console.WriteLine($"  {grupo.Key}: {grupo.Count()} → {string.Join(", ", grupo.Select(v => v.Marca))}");
        }

        // Agregados.
        Console.WriteLine($"Potencia media: {flota.Average(v => v.PotenciaMotor):F1} hp · total ruedas: {flota.Sum(v => v.NumeroRuedas)}");
        Console.WriteLine($"MaxBy velocidad: {flota.MaxBy(v => v.VelocidadMaxima)?.Marca} · ¿alguna diésel? {flota.Any(v => v.TipoCombustible == "Diésel")} · ¿todas > 50 km/h? {flota.All(v => v.VelocidadMaxima > 50)}");

        // .NET 9: CountBy e Index.
        Console.WriteLine($"CountBy combustible: {string.Join(", ", flota.CountBy(v => v.TipoCombustible).Select(p => $"{p.Key}={p.Value}"))}");
        foreach ((int indice, VehiculoMotorizado v) in flota.Take(3).Index())
        {
            Console.WriteLine($"  #{indice} {v.Marca}");
        }

        // OfType<T>: filtra Y convierte. Cast<T> solo convierte (y lanza si alguno no encaja).
        IEnumerable<Moto> motos = flota.OfType<Moto>();
        Console.WriteLine($"OfType<Moto>: cilindradas {string.Join(", ", motos.Select(m => m.Cilindrada))}");
    }

    // Paso 6: los operadores propios de AutoShop.Store/Extensions/LinqExtensions.cs.
    private static void Paso6OperadorPropio(List<VehiculoMotorizado> flota)
    {
        Console.WriteLine("\n--- Paso 6: un operador propio con yield ---");
        int llamadas = 0;
        bool EsRapido(VehiculoMotorizado v)
        {
            llamadas++;
            return v.VelocidadMaxima > 200m;
        }

        IEnumerable<VehiculoMotorizado> perezoso = flota.Filtro(EsRapido);
        Console.WriteLine($"Filtro (yield):  tras llamarlo {llamadas} evaluaciones");
        VehiculoMotorizado primero = perezoso.First();
        Console.WriteLine($"  First() → {primero.Marca}, evaluaciones: {llamadas} (se para en el primero)");

        llamadas = 0;
        IEnumerable<VehiculoMotorizado> ansioso = flota.FiltroAnsioso(EsRapido);
        Console.WriteLine($"FiltroAnsioso:   tras llamarlo {llamadas} evaluaciones (ya lo ha recorrido todo)");
        _ = ansioso.First();

        Console.WriteLine($"MasRapidosQue(200): {string.Join(", ", flota.MasRapidosQue(200m).Select(v => $"{v.Marca} {v.VelocidadMaxima}"))}");
    }
}

// ============================================================================
// Laboratorio de errores (lección 19)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0266: Where devuelve IEnumerable<T>, no List<T> ---
// internal static class LabLinq1
// {
//     public static List<Vehiculo> Probar(List<Vehiculo> flota) => flota.Where(v => v.NumeroRuedas == 2);
// }
// Solución: .ToList() al final (y decide CUÁNDO quieres ejecutar la consulta).

// --- 2 · CS1936: la sintaxis de consulta necesita un tipo con Where/Select ---
// internal static class LabLinq2
// {
//     public static object Probar(Moto moto) => from x in moto select x;
// }
// Por qué: 'from' se traduce a llamadas .Select(...); Moto no las tiene (ni como extensión).

// --- 3 · CS1624: yield solo vale en métodos que devuelven IEnumerable/IEnumerator ---
// internal static class LabLinq3
// {
//     public static List<int> Pares() { yield return 2; }
// }

// --- 4 · CS1626: no se puede hacer yield return dentro de un try con catch ---
// internal static class LabLinq4
// {
//     public static IEnumerable<int> Numeros()
//     {
//         try { yield return 1; }
//         catch (InvalidOperationException) { }
//     }
// }
// Por qué: la máquina de estados no puede "pausar" dentro de un bloque catch. Con try/finally sí se puede.

// --- 5 · CS1623: un iterador no puede tener parámetros ref, in ni out ---
// internal static class LabLinq5
// {
//     public static IEnumerable<int> Contar(ref int total) { yield return total; }
// }
