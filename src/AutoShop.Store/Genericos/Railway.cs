namespace AutoShop.Store;

// ============================================================================
// Avanzado 09 · Patrón Result y "railway oriented programming". https://www.netmentor.es/entrada/railway-oriented-programming
//
// Resultado<T> (curso intermedio, lección 15) ya representaba "o un valor, o errores". Lo que faltaba era
// ENCADENAR pasos sin escribir un 'if (!r.Exito) return ...' detrás de cada uno. La imagen es una vía de tren
// con dos raíles:
//
//   ─ Ok ──[Parsear]──[Buscar]──[Comprobar]──[Registrar]── Ok(informe)
//                 ╲         ╲            ╲
//   ─ Error ───────────────────────────────────────────── Error(...)   ← al primer fallo se cambia de raíl
//                                                                          y los pasos siguientes ya no se ejecutan
//
//   Map     T → U              transforma el valor (no puede fallar)
//   Bind    T → Resultado<U>   encadena un paso que PUEDE fallar
//   Ensure  T → bool           comprueba una condición; si no se cumple, error
//   Tap     T → (efecto)       hace algo con el valor sin cambiarlo (avisar, registrar)
//   Match   al final           convierte los dos raíles en un único valor
// Las versiones *Async permiten encadenar pasos que devuelven Task (lección 7) sin anidar awaits.
//
// Cuándo usarlo: para fallos ESPERABLES del negocio (matrícula mal escrita, vehículo desconocido, motor encendido).
// Las excepciones quedan para lo excepcional (null donde no debe, base de datos caída, un bug).
// ============================================================================
public static class Railway
{
    public static Resultado<TOut> Map<TIn, TOut>(this Resultado<TIn> resultado, Func<TIn, TOut> transformar)
    {
        ArgumentNullException.ThrowIfNull(resultado);
        ArgumentNullException.ThrowIfNull(transformar);
        return resultado.Exito ? Resultado<TOut>.Ok(transformar(resultado.Valor!)) : Resultado<TOut>.Error([.. resultado.Errores]);
    }

    public static Resultado<TOut> Bind<TIn, TOut>(this Resultado<TIn> resultado, Func<TIn, Resultado<TOut>> siguiente)
    {
        ArgumentNullException.ThrowIfNull(resultado);
        ArgumentNullException.ThrowIfNull(siguiente);
        return resultado.Exito ? siguiente(resultado.Valor!) : Resultado<TOut>.Error([.. resultado.Errores]);
    }

    public static Resultado<T> Ensure<T>(this Resultado<T> resultado, Func<T, bool> condicion, Func<T, string> error)
    {
        ArgumentNullException.ThrowIfNull(resultado);
        ArgumentNullException.ThrowIfNull(condicion);
        ArgumentNullException.ThrowIfNull(error);
        if (!resultado.Exito)
        {
            return resultado;
        }

        return condicion(resultado.Valor!) ? resultado : Resultado<T>.Error(error(resultado.Valor!));
    }

    public static Resultado<T> Tap<T>(this Resultado<T> resultado, Action<T> accion)
    {
        ArgumentNullException.ThrowIfNull(resultado);
        ArgumentNullException.ThrowIfNull(accion);
        if (resultado.Exito)
        {
            accion(resultado.Valor!);
        }

        return resultado;
    }

    public static TOut Match<T, TOut>(this Resultado<T> resultado, Func<T, TOut> siEsOk, Func<IReadOnlyList<string>, TOut> siEsError)
    {
        ArgumentNullException.ThrowIfNull(resultado);
        ArgumentNullException.ThrowIfNull(siEsOk);
        ArgumentNullException.ThrowIfNull(siEsError);
        return resultado.Exito ? siEsOk(resultado.Valor!) : siEsError(resultado.Errores);
    }

    // De un valor que puede ser null (T?) a un Resultado: el caso típico de "buscar".
    public static Resultado<T> AResultado<T>(this T? valor, string errorSiNull)
        where T : class =>
        valor is null ? Resultado<T>.Error(errorSiNull) : Resultado<T>.Ok(valor);

    // ---------------------------------------------------------------- asíncronas
    public static async Task<Resultado<TOut>> BindAsync<TIn, TOut>(this Resultado<TIn> resultado, Func<TIn, Task<Resultado<TOut>>> siguiente)
    {
        ArgumentNullException.ThrowIfNull(resultado);
        ArgumentNullException.ThrowIfNull(siguiente);
        return resultado.Exito ? await siguiente(resultado.Valor!) : Resultado<TOut>.Error([.. resultado.Errores]);
    }

    public static async Task<Resultado<TOut>> BindAsync<TIn, TOut>(this Task<Resultado<TIn>> tarea, Func<TIn, Task<Resultado<TOut>>> siguiente)
    {
        ArgumentNullException.ThrowIfNull(tarea);
        return await (await tarea).BindAsync(siguiente);
    }

    public static async Task<Resultado<TOut>> MapAsync<TIn, TOut>(this Task<Resultado<TIn>> tarea, Func<TIn, Task<TOut>> transformar)
    {
        ArgumentNullException.ThrowIfNull(tarea);
        ArgumentNullException.ThrowIfNull(transformar);
        Resultado<TIn> resultado = await tarea;
        return resultado.Exito ? Resultado<TOut>.Ok(await transformar(resultado.Valor!)) : Resultado<TOut>.Error([.. resultado.Errores]);
    }

    public static async Task<Resultado<T>> EnsureAsync<T>(this Task<Resultado<T>> tarea, Func<T, bool> condicion, Func<T, string> error)
    {
        ArgumentNullException.ThrowIfNull(tarea);
        return (await tarea).Ensure(condicion, error);
    }
}
