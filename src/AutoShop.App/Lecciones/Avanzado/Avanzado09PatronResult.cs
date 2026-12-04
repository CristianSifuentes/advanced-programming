using AutoShop.Store;
using AutoShop.Store.Inspeccion;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 09 · Patrón Result (railway oriented programming)
// https://www.netmentor.es/entrada/railway-oriented-programming
//
// En el proyecto:
//   Resultado<T>                         (curso intermedio) éxito con valor o lista de errores; inmutable
//   Railway                              Map, Bind, Ensure, Tap, Match, AResultado y BindAsync / MapAsync / EnsureAsync
//   ServicioInspeccion.IntentarInspeccionarAsync   la inspección como una cadena de pasos que pueden fallar
//   ColaTaller.Llegar, Almacen.Salida, Garaje.Aparcar   (curso intermedio) ya devolvían Resultado<T>
//
// Matices respecto al artículo:
//   - No sustituye a TODAS las excepciones. Result para fallos ESPERABLES del negocio; excepciones para errores de
//     programación o de infraestructura (lección 12 del curso intermedio: el patrón Try y cuándo lanzar).
//   - Las versiones asíncronas son lo que lo hace útil en código real: casi todos los pasos tocan la base de datos.
//   - El coste: cada paso crea un objeto. Es despreciable frente a una consulta, y mucho menor que una excepción
//     (capturar la pila cuesta microsegundos; lección 5 sobre medir).
// ============================================================================
public static class Avanzado09PatronResult
{
    public static async Task EjecutarAsync()
    {
        Paso1EncadenarSinIfs();
        await Paso2LaInspeccionEnRailes();
        Paso3ResultFrenteAExcepcion();
    }

    // Paso 1: los operadores sobre un caso pequeño: retirar piezas del almacén y calcular su coste.
    private static void Paso1EncadenarSinIfs()
    {
        Console.WriteLine("\n--- Paso 1: Map, Bind, Ensure y Match ---");
        Almacen almacen = new();
        almacen.Entrada("PF-123", 3);

        foreach (int unidades in new[] { 2, 5 })
        {
            string mensaje = Resultado<int>.Ok(unidades)
                .Ensure(u => u <= 4, u => $"Pedido de {u} unidades: el máximo por orden es 4")
                .Bind(u => almacen.Salida("PF-123", u).Map(quedan => (Pedidas: u, Quedan: quedan)))   // Salida ya devolvía Resultado<int>
                .Map(p => (p.Pedidas, p.Quedan, Coste: p.Pedidas * 34.90m))
                .Tap(p => Console.WriteLine($"  (salida registrada: quedan {p.Quedan})"))
                .Match(
                    p => $"OK: {p.Pedidas} filtros, {p.Coste:F2} €",
                    errores => $"Error: {string.Join("; ", errores)}");
            Console.WriteLine($"Pedir {unidades} → {mensaje}");
        }
    }

    // Paso 2: la inspección completa. Cada caso sale por un raíl distinto y NINGUNO lanza excepciones.
    private static async Task Paso2LaInspeccionEnRailes()
    {
        Console.WriteLine("\n--- Paso 2: la inspección en raíles ---");
        RepositorioVehiculosEnMemoria repositorio = new();
        Coche parado = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera");
        Coche arrancado = new("Seat", "Ibiza", 190m, 4, 95m, "Gasolina", "Delantera");
        arrancado.Arrancar();
        repositorio.Registrar("1234 BCD", parado);
        repositorio.Registrar("5678 DFG", arrancado);
        ServicioInspeccion servicio = new(repositorio, new NotificadorSilencioso(), TimeProvider.System);
        Inspector inspector = new(ReglasInspeccion.Basicas);

        foreach (string matricula in new[] { "1234-bcd", "12A4 BCD", "0000 BBB", "5678 DFG" })
        {
            Resultado<InformeInspeccion> resultado = await servicio.IntentarInspeccionarAsync(matricula, inspector, "dueno@example.com");
            Console.WriteLine($"  {matricula,-9} → {resultado.Match(i => $"inspeccionado, aprobado = {i.Aprobado}", e => e[0])}");
        }
    }

    // Paso 3: el mismo "no encontrado" con excepción y con Result.
    private static void Paso3ResultFrenteAExcepcion()
    {
        Console.WriteLine("\n--- Paso 3: Result frente a excepción ---");
        Console.WriteLine("InspeccionarAsync (excepciones):    quien llama debe saber qué excepciones capturar; el compilador no se lo dice.");
        Console.WriteLine("IntentarInspeccionarAsync (Result): el tipo de retorno ya dice que puede fallar, y hay que mirar Exito o usar Match.");
        Console.WriteLine("Regla práctica: Result si el que llama puede hacer algo con el fallo; excepción si no (bug, infraestructura).");
    }

    private sealed class NotificadorSilencioso : INotificador
    {
        public Task EnviarAsync(string destinatario, string mensaje, CancellationToken cancelacion = default) => Task.CompletedTask;
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 09)
// ============================================================================

// --- 1 · CS0029: Map espera una función que devuelve el VALOR, no otro Resultado (eso es Bind) ---
// Resultado<int> r = Resultado<int>.Ok(1).Map(x => Resultado<int>.Ok(x + 1));
// Con Map, el tipo sería Resultado<Resultado<int>>: "un resultado dentro de otro". Bind lo aplana.

// --- 2 · CS1061: Resultado<T> no tiene Valor "seguro"; Value no existe ---
// int v = Resultado<int>.Ok(1).Value;
// Se lee con Match, o mirando Exito antes de usar Valor (que es T? por si hubo error).
