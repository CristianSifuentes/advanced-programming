using System.Numerics;

namespace AutoShop.Store;

// Lección 31 · Un enum [Flags]: un coche puede tener VARIOS extras a la vez, y cada extra es un BIT.
//
//   Equipamiento e = AireAcondicionado | Navegador;   →  0b0000_0011 = 3
//
// Lo que [Flags] NO hace: no convierte los valores en bits. Los valores son los que se escriben;
// por eso se usan potencias de 2 (1 << n). El atributo solo cambia ToString() y Enum.Parse
// para que muestren y lean combinaciones ("AireAcondicionado, Navegador").
//
// ushort (16 bits) como tipo subyacente: caben 16 extras y en la base de datos ocupa 2 bytes.
[Flags]
public enum Equipamiento : ushort
{
    Ninguno = 0,
    AireAcondicionado = 1 << 0,        // 0b0000_0001 =   1
    Navegador = 1 << 1,                // 0b0000_0010 =   2
    SensoresAparcamiento = 1 << 2,     // 0b0000_0100 =   4
    CamaraTrasera = 1 << 3,            // 0b0000_1000 =   8
    AsientosCalefactables = 1 << 4,    // 0b0001_0000 =  16
    TechoSolar = 1 << 5,               // 0b0010_0000 =  32
    ControlCrucero = 1 << 6,           // 0b0100_0000 =  64
    EngancheRemolque = 1 << 7,          // 0b1000_0000 = 128

    // Combinaciones con nombre: no son bits nuevos, son la unión de otros.
    PackConfort = AireAcondicionado | AsientosCalefactables | ControlCrucero,
    PackTecnologia = Navegador | SensoresAparcamiento | CamaraTrasera,
    Todo = PackConfort | PackTecnologia | TechoSolar | EngancheRemolque,
}

// Lección 33 · Antes (lección 31) eran métodos de extensión clásicos: static + 'this Equipamiento'.
// Ahora es un BLOQUE 'extension' de C# 14, que además permite PROPIEDADES, miembros ESTÁTICOS y operadores.
//
//   public static int Cantidad(this Equipamiento e) => ...;      →  e.Cantidad()   (método)
//   extension(Equipamiento e) { public int Cantidad => ...; }    →  e.Cantidad     (propiedad)
//
// Un enum no puede tener miembros propios. Con extensiones, en la práctica, sí.
public static class EquipamientoExtensions
{
    // Miembros de INSTANCIA: 'equipamiento' es el receptor, como el 'this' de antes.
    extension(Equipamiento equipamiento)
    {
        // "Tiene TODOS estos": los bits pedidos, filtrados con &, siguen siendo los pedidos.
        // Hace lo mismo que HasFlag, pero dice explícitamente que con un pack se exige el pack entero.
        public bool TieneTodo(Equipamiento pedidos) => (equipamiento & pedidos) == pedidos;

        // "Tiene ALGUNO de estos": al filtrar queda al menos un bit.
        public bool TieneAlguno(Equipamiento pedidos) => (equipamiento & pedidos) != 0;

        // Cuántos extras (bits a 1). PopCount es UNA instrucción del procesador (popcnt / cnt).
        // Es un dato del valor, sin parámetros ni coste: tiene más sentido como propiedad que como método.
        public int Cantidad => BitOperations.PopCount((uint)equipamiento);

        // Solo bits que existen: (Equipamiento)256 compila y no corresponde a ningún extra.
        // Enum.IsDefined no sirve para combinaciones: IsDefined(AireAcondicionado | TechoSolar) es false.
        public bool EsValido => (equipamiento & ~Equipamiento.Todo) == 0;

        // Los extras sueltos (sin los packs), en orden de bit.
        public IEnumerable<Equipamiento> Extras => Equipamiento.ExtrasDisponibles.Where(e => equipamiento.HasFlag(e));
    }

    // Miembros ESTÁTICOS (bloque sin nombre de receptor): se usan como Equipamiento.ExtrasDisponibles,
    // igual que si estuvieran declarados dentro del propio enum.
    extension(Equipamiento)
    {
        public static IReadOnlyList<Equipamiento> ExtrasDisponibles =>
            [.. Enum.GetValues<Equipamiento>().Where(e => BitOperations.IsPow2((uint)e))];

        // Operador de extensión: 'a + b' une extras (equivale a a | b). E + E no existe en C#,
        // así que este operador se usa. Con '-' NO serviría: ya existe uno predefinido para enums
        // (resta los números) y ese gana siempre. Lo enseña el paso 4 de la lección 33.
        public static Equipamiento operator +(Equipamiento izquierda, Equipamiento derecha) => izquierda | derecha;
    }
}
