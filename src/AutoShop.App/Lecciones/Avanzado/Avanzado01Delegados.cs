using AutoShop.Store;
using AutoShop.Store.Inspeccion;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 01 · Delegados
// https://www.netmentor.es/entrada/delegados-csharp
//
// En el proyecto:
//   ReglaInspeccion        el tipo delegado: string? (VehiculoMotorizado)
//   ReglasInspeccion       métodos estáticos que encajan en él
//   LimiteVelocidad        un método de INSTANCIA como regla (Delegate.Target)
//   Inspector              un delegado multicast con todas las reglas
//   ServicioInspeccion     Inspeccionar(matricula, inspector, email): los defectos salen de las reglas
//
// Matices respecto al artículo:
//   - "Un delegado es un puntero a una función": es un OBJETO (hereda de MulticastDelegate) que guarda
//     el método y, si es de instancia, el objeto sobre el que llamarlo. Por eso es seguro en tipos.
//   - Func/Action/Predicate son delegados genéricos ya declarados. Sirven casi siempre, pero un tipo propio
//     con nombre (ReglaInspeccion) documenta la intención y se lee mejor en una firma pública.
//   - Un multicast con valor de retorno solo devuelve el del ÚLTIMO método (paso 3).
// ============================================================================
public static class Avanzado01Delegados
{
    public static async Task EjecutarAsync()
    {
        Paso1DeclararYUsar();
        Paso2FuncActionPredicate();
        Paso3Multicast();
        Paso4Inmutables();
        await Paso5EnElServicio();
    }

    private static Coche CocheConRuedaGastada()
    {
        Coche coche = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera");
        coche.CambiarNeumatico(0, new Neumatico(1.6m, 85));
        return coche;
    }

    // Paso 1: un método se guarda en una variable y se llama a través de ella.
    private static void Paso1DeclararYUsar()
    {
        Console.WriteLine("\n--- Paso 1: declarar, asignar e invocar ---");
        ReglaInspeccion regla = ReglasInspeccion.NeumaticosGastados;   // "method group": sin paréntesis, no se llama
        Coche coche = CocheConRuedaGastada();

        Console.WriteLine($"regla(coche)        → {regla(coche)}");
        Console.WriteLine($"regla.Invoke(coche) → {regla.Invoke(coche)}  (es lo mismo)");
        Console.WriteLine($"Method = {regla.Method.Name} · Target = {regla.Target?.ToString() ?? "null (método estático)"}");

        LimiteVelocidad ciudad = new(50m);
        ReglaInspeccion deInstancia = ciudad.Revisar;
        Console.WriteLine($"Regla de instancia: Method = {deInstancia.Method.Name} · Target = {deInstancia.Target?.GetType().Name} (límite {ciudad.MaximaPermitida})");
    }

    // Paso 2: los delegados genéricos de .NET y la diferencia con un tipo propio.
    private static void Paso2FuncActionPredicate()
    {
        Console.WriteLine("\n--- Paso 2: Func, Action y Predicate ---");
        Func<VehiculoMotorizado, string?> comoFunc = ReglasInspeccion.PresionBaja;   // último tipo genérico = retorno
        Action<string> escribir = Console.WriteLine;                                   // sin retorno
        Predicate<VehiculoMotorizado> gastado = v => ReglasInspeccion.NeumaticosGastados(v) is not null;

        Coche coche = CocheConRuedaGastada();
        escribir($"Func     → {comoFunc(coche)}");
        escribir($"Predicate → {gastado(coche)}");

        // Misma firma NO es mismo tipo: Func<...> y ReglaInspeccion son tipos distintos (CS0029, laboratorio 2).
        // Para pasar de uno a otro se crea un delegado nuevo a partir del método del primero.
        ReglaInspeccion convertida = new(comoFunc);
        escribir($"Func → ReglaInspeccion con new(...): {convertida(coche)}");
    }

    // Paso 3: multicast. Con retorno, solo sobrevive el último resultado.
    private static void Paso3Multicast()
    {
        Console.WriteLine("\n--- Paso 3: multicast ---");
        Inspector inspector = new(ReglasInspeccion.Basicas);
        Coche coche = CocheConRuedaGastada();

        Console.WriteLine($"Reglas en el delegado: {inspector.TotalReglas}");
        Console.WriteLine($"Invocar el multicast:    {inspector.RevisarSoloUltima(coche) ?? "null"}   ← solo la ÚLTIMA regla (CamionAlLimite)");
        Console.WriteLine($"Con GetInvocationList(): {string.Join(" | ", inspector.Revisar(coche))}");
    }

    // Paso 4: += y -= crean delegados nuevos.
    private static void Paso4Inmutables()
    {
        Console.WriteLine("\n--- Paso 4: los delegados son inmutables ---");
        ReglaInspeccion original = ReglasInspeccion.NeumaticosGastados;
        ReglaInspeccion copia = original;
        original += ReglasInspeccion.PresionBaja;

        Console.WriteLine($"original: {original.GetInvocationList().Length} métodos · copia: {copia.GetInvocationList().Length} método");
        Console.WriteLine($"ReferenceEquals(original, copia) = {ReferenceEquals(original, copia)}");

        Inspector inspector = new(ReglasInspeccion.Basicas);
        Console.WriteLine($"Quitar una regla que está: {inspector.Quitar(ReglasInspeccion.PresionBaja)} · que no está: {inspector.Quitar(ReglasInspeccion.PresionBaja)}");
    }

    // Paso 5: el servicio de inspección ya no recibe los defectos, los obtiene de las reglas.
    private static async Task Paso5EnElServicio()
    {
        Console.WriteLine("\n--- Paso 5: reglas en ServicioInspeccion ---");
        RepositorioVehiculosEnMemoria repositorio = new();
        repositorio.Registrar("1234 BCD", CocheConRuedaGastada());
        ServicioInspeccion servicio = new(repositorio, new NotificadorConsola(), TimeProvider.System);

        Inspector inspector = new(ReglasInspeccion.Basicas);
        inspector.Agregar(new LimiteVelocidad(120m).Revisar);

        InformeInspeccion informe = await servicio.InspeccionarAsync("1234-bcd", inspector, "dueno@example.com");
        Console.WriteLine($"Aprobado: {informe.Aprobado} · Defectos: {string.Join("; ", informe.Defectos)}");
    }

    private sealed class NotificadorConsola : INotificador
    {
        public Task EnviarAsync(string destinatario, string mensaje, CancellationToken cancelacion = default)
        {
            Console.WriteLine($"  [aviso a {destinatario}] {mensaje}");
            return Task.CompletedTask;
        }
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 01)
// Descomenta UN caso cada vez y ejecuta `dotnet build`.
// ============================================================================

// --- 1 · CS0407: el retorno no encaja con la firma del delegado ---
// ReglaInspeccion mala = Console.WriteLine;
// El compilador elige WriteLine(object) (el parámetro sí encaja: un vehículo es un object), pero devuelve void,
// no string?. Si tampoco encajara ningún parámetro, el error sería CS0123.

// --- 2 · CS0029: misma firma, tipos distintos ---
// Func<VehiculoMotorizado, string?> f = ReglasInspeccion.PresionBaja;
// ReglaInspeccion r = f;
// Solución: ReglaInspeccion r = new(f);   o   r = f.Invoke;

// --- 3 · CS0428: un method group solo se convierte en un DELEGADO ---
// int n = ReglasInspeccion.PresionBaja;

// --- 4 · CS0149: se esperaba un nombre de método ---
// ReglaInspeccion regla = new ReglaInspeccion(ReglasInspeccion.PresionBaja(null!));
// Se está pasando el RESULTADO de la llamada (string?), no el método.
