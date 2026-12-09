namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Curso de programación avanzada · https://www.netmentor.es/curso/programacion-avanzada
//
// Cada lección es una clase AvanzadoNN<Tema> con un método EjecutarAsync() (casi todas las lecciones
// del curso avanzado tienen algo asíncrono, así que el contrato común es Task, no void).
//
//   dotnet run --project src/AutoShop.App              → todas las lecciones avanzadas, en orden
//   dotnet run --project src/AutoShop.App -- 7 9       → solo las lecciones 7 y 9
//   dotnet run --project src/AutoShop.App -- intermedio → las demostraciones del curso intermedio
// ============================================================================
public static class CursoAvanzado
{
    // Lección 1 · Un registro de delegados: cada lección es un Func<Task> guardado en una lista.
    // El menú no conoce las clases de las lecciones: solo sabe invocar el delegado que se le dio.
    private static readonly IReadOnlyList<(int Numero, string Titulo, Func<Task> Ejecutar)> Lecciones =
    [
        (1, "Delegados", Avanzado01Delegados.EjecutarAsync),
        (2, "Eventos", Avanzado02Eventos.EjecutarAsync),
        (3, "Expresiones lambda", Avanzado03Lambdas.EjecutarAsync),
        (4, "Covarianza y contravarianza", Avanzado04Varianza.EjecutarAsync),
        (5, "Rendimiento", Avanzado05Rendimiento.EjecutarAsync),
        (6, "Base de datos MySQL", Avanzado06MySql.EjecutarAsync),
        (7, "Programación asíncrona", Avanzado07Asincronia.EjecutarAsync),
        (8, "Inmutabilidad", Avanzado08Inmutabilidad.EjecutarAsync),
        (9, "Patrón Result", Avanzado09PatronResult.EjecutarAsync),
        (10, "Tests de integración", Avanzado10TestsIntegracion.EjecutarAsync),
        (11, "IDisposable", Avanzado11IDisposable.EjecutarAsync),
        (12, "yield", Avanzado12Yield.EjecutarAsync),
        (13, "HttpClient", Avanzado13HttpClient.EjecutarAsync),
        (14, "Localización", Avanzado14Localizacion.EjecutarAsync),
        (15, "SignalR", Avanzado15SignalR.EjecutarAsync),
        (16, "Comparar objetos", Avanzado16CompararObjetos.EjecutarAsync),
        (17, "Logs", Avanzado17Logs.EjecutarAsync),
        (18, "Native AOT", Avanzado18NativeAot.EjecutarAsync),
        (19, "Thread pool starvation", Avanzado19ThreadPoolStarvation.EjecutarAsync),
        (20, "var o tipo concreto", Avanzado20Var.EjecutarAsync),
        (21, "Utilidad de los tests de integración", Avanzado21UtilidadTestsIntegracion.EjecutarAsync),
        (22, "ValueTask", Avanzado22ValueTask.EjecutarAsync),
        (23, "Channels", Avanzado23Channels.EjecutarAsync),
        (24, "Qué hace la CPU con código síncrono y asíncrono", Avanzado24CpuSincronoAsincrono.EjecutarAsync),
    ];

    public static async Task EjecutarAsync(IReadOnlyList<string> argumentos)
    {
        ArgumentNullException.ThrowIfNull(argumentos);

        HashSet<int> elegidas = [.. argumentos.Select(a => int.TryParse(a, out int n) ? n : -1)];
        if (elegidas.Contains(-1))
        {
            Console.WriteLine("Uso: dotnet run --project src/AutoShop.App [-- <número de lección>...] | [-- intermedio]");
            return;
        }

        foreach ((int numero, string titulo, Func<Task> ejecutar) in Lecciones)
        {
            if (elegidas.Count > 0 && !elegidas.Contains(numero))
            {
                continue;
            }

            Console.WriteLine($"\n=== Avanzado {numero:D2} · {titulo} ===");
            await ejecutar();
        }
    }
}
