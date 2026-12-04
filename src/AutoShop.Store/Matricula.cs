using System.Diagnostics.CodeAnalysis;

namespace AutoShop.Store;

// Lección 22 · Operadores de conversión (implicit / explicit) en un "objeto de valor".
//
// Hasta ahora una matrícula era un string: nada impedía pasar "hola" donde se esperaba una.
// Matricula es un tipo propio que SOLO puede contener matrículas válidas y normalizadas.
//
// Las dos conversiones, y por qué cada una es como es (regla de .NET):
//   implicit → solo si NUNCA falla y NO pierde información.
//   explicit → si puede fallar o perder información: obliga a escribir el cast, (Matricula)"…",
//              para que quien lee el código vea que ahí hay un riesgo.
//
//   Matricula → string : implicit. Toda matrícula es un texto válido. No puede fallar.
//   string → Matricula : explicit. "hola" no es una matrícula: puede lanzar FormatException.
//
// Es lo mismo que hace C# con los números: int → long es implícito; long → int, explícito (cast).
//
// readonly record struct: valor pequeño e inmutable, con igualdad por valor (lección 23).
public readonly record struct Matricula : IParsable<Matricula>
{
    public string Valor { get; }

    // Constructor privado: la ÚNICA forma de crear una es pasar por la validación (Parse / TryParse / cast).
    private Matricula(string valorNormalizado) => Valor = valorNormalizado;

    // ¡Ojo! Un struct siempre tiene el estado "por defecto" (todo a cero): default(Matricula) tiene Valor null.
    // Por eso ToString() se protege. Es la gran limitación de los structs como objetos de valor.
    public override string ToString() => Valor ?? "(sin matrícula)";

    // implicit: Matricula → string. Permite usar una Matricula donde se espera un string sin escribir nada.
    public static implicit operator string(Matricula matricula) => matricula.ToString();

    // explicit: string → Matricula. Hay que escribir el cast: (Matricula)"1234 BCD".
    public static explicit operator Matricula(string texto) => Parse(texto, provider: null);

    // IParsable<T> (.NET 7): el contrato estándar de "se puede crear a partir de un texto".
    // Son miembros static abstract de interfaz (como INumber<T> en la lección 15).
    public static Matricula Parse(string s, IFormatProvider? provider) =>
        TryParse(s, provider, out Matricula resultado)
            ? resultado
            : throw new FormatException($"'{s}' no es una matrícula válida (formato 1234 BCD).");

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Matricula result)
    {
        string? normalizada = s is null ? null : Patrones.NormalizarMatricula(s);   // regex de la lección 20
        result = normalizada is null ? default : new Matricula(normalizada);
        return normalizada is not null;
    }

    public static Matricula Parse(string s) => Parse(s, provider: null);
}
