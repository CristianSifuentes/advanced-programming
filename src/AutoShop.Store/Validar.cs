using System.Numerics;

namespace AutoShop.Store;

// La "clase Util" bien hecha: estática, con un único propósito y un nombre que lo dice.
// Reúne la validación "debe ser mayor que cero" que antes se repetía en
// VehiculoMotorizado, Camion y Pieza.
public static class Validar
{
    // Lección 15 · MÉTODO GENÉRICO en una clase NO genérica, con "matemática genérica" (C# 11 / .NET 7).
    //
    // Antes: MayorQueCero(decimal valor, ...) → solo servía para decimal.
    // Para validar la cilindrada (int) habría que copiar el método cambiando el tipo.
    //
    // Ahora: T es "cualquier tipo numérico". La restricción INumber<T> es una interfaz con miembros
    // ESTÁTICOS abstractos (T.Zero, los operadores <, >, +...). Sin ella, 'valor <= T.Zero' no compila:
    // el compilador no sabe si T tiene el operador <= (CS0019).
    //
    // Las llamadas existentes no cambian: Validar.MayorQueCero(potencia, ...) deduce T = decimal
    // (inferencia de tipos). Se puede escribir explícito: Validar.MayorQueCero<int>(ejes, ...).
    //
    // Por debajo: para tipos de VALOR (int, decimal) el JIT genera una versión especializada del
    // método para cada T, así que no hay boxing ni llamadas a interfaz: es tan rápido como el original.
    public static T MayorQueCero<T>(T valor, string nombreParametro)
        where T : INumber<T>
    {
        if (valor <= T.Zero)
        {
            throw new ArgumentOutOfRangeException(nombreParametro, $"{nombreParametro} debe ser mayor que cero.");
        }

        return valor;
    }
}
