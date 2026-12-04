namespace AutoShop.Store;

// Lección 15 · CLASE GENÉRICA: el OperationResult<T> del artículo, aplicado a AutoShop.
//
// Sin genéricos haría falta un ResultadoMoto, un ResultadoCoche, un ResultadoCamion...
// iguales salvo el tipo del valor. Con <T> se escribe una vez y el tipo se elige al usarla:
//   Resultado<Moto>   → Valor es Moto (sin cast)
//   Resultado<decimal> → Valor es decimal (sin boxing)
//
// Mejoras sobre la versión del artículo:
//   - Inmutable: se crea con Ok(...) o Error(...) y no cambia (el artículo tiene setters públicos
//     y una MessageList que cualquiera puede modificar: lección 3, encapsulamiento).
//   - El constructor es privado: no puede existir un resultado "a medias".
//   - Valor es T? : si hubo error no hay valor, y el compilador obliga a comprobarlo.
public sealed class Resultado<T>
{
    // Campo ESTÁTICO en una clase genérica: hay uno POR CADA T.
    // Resultado<Moto>.Creados y Resultado<Coche>.Creados son contadores distintos.
    private static int _creados;
    public static int Creados => _creados;

    public bool Exito { get; }
    public T? Valor { get; }
    public IReadOnlyList<string> Errores { get; }

    private Resultado(bool exito, T? valor, IReadOnlyList<string> errores)
    {
        Exito = exito;
        Valor = valor;
        Errores = errores;
        // Avanzado 09 · Interlocked: desde la lección 7 se crean Resultados en paralelo (InspeccionarVariasAsync) y
        // '_creados++' (leer, sumar, escribir) podría perder incrementos si dos hilos lo hacen a la vez.
        Interlocked.Increment(ref _creados);
    }

    // Métodos de fábrica estáticos: dentro de la clase genérica, T ya está fijado.
    public static Resultado<T> Ok(T valor) => new(true, valor, []);

    public static Resultado<T> Error(params string[] errores) => new(false, default, errores);

    // Lección 22 · El ejemplo del artículo: un valor T se convierte SOLO en un Resultado<T> correcto.
    //   return vehiculo;          en vez de   return Resultado<TVehiculo>.Ok(vehiculo);
    // Es implicit porque no puede fallar ni perder nada: todo valor es un "Ok" válido.
    // Limitación: C# no aplica conversiones definidas por el usuario desde/hacia INTERFACES.
    // Con T = IInspeccionable, convertir desde una variable IInspeccionable no compila (CS0029): hay que usar Ok(...).
    public static implicit operator Resultado<T>(T valor) => Ok(valor);

    public override string ToString() =>
        Exito ? $"Ok({Valor})" : $"Error({string.Join("; ", Errores)})";
}
