using System.Diagnostics;
using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 12 del curso · Crear excepciones en C#
// https://www.netmentor.es/entrada/Crear-excepciones-csharp
//
// Una excepción personalizada es una clase que hereda de Exception. Su valor está en dos cosas:
//   1. El TIPO dice qué ha pasado → se puede atrapar solo ese error (catch (CargaExcedidaException)).
//   2. Las PROPIEDADES llevan el contexto → nadie tiene que analizar el texto del mensaje.
//
// En el proyecto (AutoShop.Store/Excepciones/):
//   AutoShopException (abstract)
//   ├── CargaExcedidaException     ← Camion.Cargar
//   └── AlbaranInvalidoException   ← Camion.CargarDesdeAlbaran (envuelve una FormatException)
// ============================================================================
public static class Leccion12Excepciones
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 12 · Excepciones ===");

        Paso1ExcepcionConDatos();
        Paso2JerarquiaYOrden();
        Paso3InnerException();
        Paso4ThrowFrenteAThrowEx();
        Paso5ConstruirNoEsLanzar();
        Paso6Finally();
        Paso7PatronTry();
    }

    private static Camion NuevoCamion() => new("MAN", "TGX", 110m, 540m, "Diésel", 10000m, 3);

    // Paso 1: lanzar la excepción propia y usar sus datos (con un filtro 'when').
    private static void Paso1ExcepcionConDatos()
    {
        Console.WriteLine("\n--- Paso 1: excepción con datos ---");
        Camion camion = NuevoCamion();
        camion.Cargar(9800m);

        foreach (decimal kilos in new[] { 300m, 4000m })
        {
            try
            {
                camion.Cargar(kilos);
            }
            // Filtro de excepción: el catch solo se aplica si la condición es true.
            // Si es false, es como si este catch no existiera y la búsqueda sigue con el siguiente.
            catch (CargaExcedidaException ex) when (ex.Exceso <= 500m)
            {
                Console.WriteLine($"Pide {ex.KilosSolicitados} kg, sobran {ex.Exceso} kg → se carga lo que cabe en otro viaje");
            }
            catch (CargaExcedidaException ex)
            {
                Console.WriteLine($"Pide {ex.KilosSolicitados} kg, sobran {ex.Exceso} kg → se rechaza: {ex.Message}");
            }
        }

        // Por qué 'when' y no un if dentro del catch: el filtro se evalúa ANTES de deshacer la pila.
        // Si no se cumple, la excepción sigue intacta su camino, y en el depurador se ve dónde nació.
    }

    // Paso 2: atrapar por la base y el orden de los catch.
    private static void Paso2JerarquiaYOrden()
    {
        Console.WriteLine("\n--- Paso 2: jerarquía y orden de los catch ---");
        Camion camion = NuevoCamion();

        Action[] operaciones =
        [
            () => camion.Cargar(50000m),                 // CargaExcedidaException
            () => camion.CargarDesdeAlbaran("muchos"),   // AlbaranInvalidoException
            () => camion.Cargar(-5m),                    // ArgumentOutOfRangeException (no es del dominio)
        ];

        foreach (Action operacion in operaciones)
        {
            try
            {
                operacion();
            }
            // De lo más concreto a lo más general. Al revés no compila (CS0160): el catch general
            // se lo llevaría todo y el concreto no se ejecutaría nunca.
            catch (AutoShopException ex)
            {
                Console.WriteLine($"Regla de negocio ({ex.GetType().Name}): {ex.Message}");
            }
            catch (ArgumentException ex)
            {
                // ArgumentOutOfRangeException hereda de ArgumentException: también entra aquí.
                Console.WriteLine($"Argumento inválido ({ex.GetType().Name}), parámetro '{ex.ParamName}'");
            }
            // No hay catch (Exception): un NullReferenceException es un fallo de programación y debe
            // verse, no esconderse. Atrapar Exception "por si acaso" oculta bugs.
        }
    }

    // Paso 3: envolver una excepción técnica en una del dominio sin perder la original.
    private static void Paso3InnerException()
    {
        Console.WriteLine("\n--- Paso 3: InnerException ---");
        Camion camion = NuevoCamion();

        try
        {
            camion.CargarDesdeAlbaran("12.000,5");   // coma decimal: con InvariantCulture no es un número válido
        }
        catch (AlbaranInvalidoException ex)
        {
            Console.WriteLine($"Dominio: {ex.Message}");
            Console.WriteLine($"Causa:   {ex.InnerException?.GetType().Name}: {ex.InnerException?.Message}");

            // ToString() muestra la cadena completa: la excepción, " ---> " la interna, y ambas pilas.
            bool muestraInterna = ex.ToString().Contains("---> System.FormatException", StringComparison.Ordinal);
            Console.WriteLine($"ToString() incluye la interna: {muestraInterna}");
        }

        camion.CargarDesdeAlbaran("2500.5");
        Console.WriteLine($"Albarán válido → carga {camion.CargaActual} kg");
    }

    // Paso 4: 'throw;' conserva la pila de llamadas; 'throw ex;' la reinicia.
    private static void Paso4ThrowFrenteAThrowEx()
    {
        Console.WriteLine("\n--- Paso 4: throw; frente a throw ex; ---");

        try
        {
            RelanzarBien();
        }
        catch (CargaExcedidaException ex)
        {
            // La pila sigue apuntando a Camion.Cargar, que es donde nació el error.
            Console.WriteLine($"throw;    → la pila empieza en: {PrimerMetodo(ex)}");
        }

        try
        {
            RelanzarConContexto();
        }
        catch (InvalidOperationException ex)
        {
            // Envolver también conserva el origen: está en InnerException.
            Console.WriteLine($"envolver  → la pila empieza en: {PrimerMetodo(ex)}, la interna en: {PrimerMetodo(ex.InnerException!)}");
        }

        // 'throw ex;' haría que la pila empezara en RelanzarBien y se perdería Camion.Cargar.
        // En este proyecto ni compila: el analizador CA2200 lo marca y TreatWarningsAsErrors lo convierte
        // en error (ver el laboratorio, caso 4).
    }

    private static void RelanzarBien()
    {
        try
        {
            NuevoCamion().Cargar(99999m);
        }
        catch (CargaExcedidaException)
        {
            Console.WriteLine("(registro el error y lo dejo seguir)");
            throw;   // relanza LA MISMA excepción, con su pila original
        }
    }

    private static void RelanzarConContexto()
    {
        try
        {
            NuevoCamion().Cargar(99999m);
        }
        catch (CargaExcedidaException ex)
        {
            throw new InvalidOperationException("No se pudo preparar el envío.", ex);
        }
    }

    // Primera línea de la pila de llamadas: el método donde se lanzó.
    private static string PrimerMetodo(Exception ex) =>
        new StackTrace(ex).GetFrame(0)?.GetMethod()?.Name ?? "(sin pila)";

    // Paso 5: crear una excepción no es lanzarla (y por qué el ejemplo del artículo es peligroso).
    private static void Paso5ConstruirNoEsLanzar()
    {
        Console.WriteLine("\n--- Paso 5: construir no es lanzar ---");

        // Una excepción es un objeto normal. Crearla no hace nada: no se lanza, no se registra.
        CargaExcedidaException ex = new(100m, 9950m, 10000m);
        Console.WriteLine($"Creada pero no lanzada → StackTrace es null: {ex.StackTrace is null}");

        // El artículo pone Console.WriteLine y EnviarEmailAlerta DENTRO del constructor de la excepción.
        // Problemas:
        //  - Se ejecuta al CREARLA, aunque nadie la lance (como aquí arriba) o en un test que la construye.
        //  - Si el email falla, el constructor lanza OTRA excepción y la original se pierde.
        //  - Quien la atrapa y la trata (p. ej. reintenta) ya no puede evitar el email.
        // Lo correcto: la excepción solo DESCRIBE el error. Registrar o avisar es trabajo de quien
        // la atrapa (un catch, o un middleware global en una web).
    }

    // Paso 6: finally se ejecuta siempre, también con return o con excepción.
    private static void Paso6Finally()
    {
        Console.WriteLine("\n--- Paso 6: finally ---");
        Console.WriteLine($"Resultado: {Repostar(true)}");
        try
        {
            Repostar(false);
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"Atrapada fuera: {ex.Message}");
        }
    }

    private static string Repostar(bool surtidorOk)
    {
        Console.WriteLine("  abrir tapón");
        try
        {
            if (!surtidorOk)
            {
                throw new InvalidOperationException("Surtidor averiado");
            }
            return "depósito lleno";   // el return espera a que termine el finally
        }
        finally
        {
            Console.WriteLine("  cerrar tapón (finally)");   // se ejecuta en los dos casos
        }
        // 'using' es un try/finally escrito por el compilador que llama a Dispose() en el finally.
    }

    // Paso 7: excepciones para lo EXCEPCIONAL; para lo esperable, el patrón Try.
    private static void Paso7PatronTry()
    {
        Console.WriteLine("\n--- Paso 7: patrón Try y coste de una excepción ---");
        Camion camion = NuevoCamion();

        Console.WriteLine($"TryCargar(8000):  {camion.TryCargar(8000m)}");
        Console.WriteLine($"TryCargar(5000):  {camion.TryCargar(5000m)} (no cabe, sin excepción)");

        // Medida orientativa (cambia según la máquina): misma pregunta "¿cabe?", resuelta de dos formas.
        const int veces = 20_000;
        Stopwatch reloj = Stopwatch.StartNew();
        for (int i = 0; i < veces; i++)
        {
            try
            {
                camion.Cargar(5000m);
            }
            catch (CargaExcedidaException)
            {
            }
        }
        double conExcepcion = reloj.Elapsed.TotalMilliseconds;

        reloj.Restart();
        for (int i = 0; i < veces; i++)
        {
            _ = camion.TryCargar(5000m);
        }
        double conTry = reloj.Elapsed.TotalMilliseconds;

        Console.WriteLine($"{veces} intentos fallidos → con excepción: {conExcepcion:F1} ms · con Try: {conTry:F2} ms");
        // Lanzar es caro porque el runtime captura la pila de llamadas y recorre los marcos buscando un catch.
        // Por eso existen int.TryParse, Dictionary.TryGetValue... y aquí Camion.TryCargar.
    }
}

// ============================================================================
// Laboratorio de errores (lección 12)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0029: solo se puede lanzar algo que herede de System.Exception ---
// (Ojo: muchas guías citan CS0155 para esto; el compilador actual lo informa como CS0029,
//  "no se puede convertir Camion en Exception": throw exige una expresión de tipo Exception.)
// internal static class LabExcepciones1
// {
//     public static void Fallar() => throw new Camion("MAN", "TGX", 110m, 540m, "Diésel", 10000m, 3);
// }

// --- 2 · CS0160: un catch anterior ya atrapa todo lo de este tipo ---
// internal static class LabExcepciones2
// {
//     public static void Probar(Camion camion)
//     {
//         try { camion.Cargar(1m); }
//         catch (AutoShopException) { }
//         catch (CargaExcedidaException) { }   // nunca se ejecutaría: es una AutoShopException
//     }
// }

// --- 3 · CS0156: 'throw;' sin nada solo vale dentro de un catch ---
// internal static class LabExcepciones3
// {
//     public static void Fallar() { throw; }
// }

// --- 4 · CA2200: 'throw ex;' pierde la pila original (aviso → error por TreatWarningsAsErrors) ---
// internal static class LabExcepciones4
// {
//     public static void Probar(Camion camion)
//     {
//         try { camion.Cargar(1m); }
//         catch (CargaExcedidaException ex) { throw ex; }
//     }
// }
// Solución: 'throw;' o envolver: throw new InvalidOperationException("...", ex);

// --- 5 · CS0144: AutoShopException es abstract ---
// internal static class LabExcepciones5
// {
//     public static void Fallar() => throw new AutoShopException("algo");
// }
// Por qué: no existe "un error de AutoShop" sin más; hay que lanzar uno concreto.
