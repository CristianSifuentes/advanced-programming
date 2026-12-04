using System.Runtime.CompilerServices;
using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 23 del curso · Tipos por valor y por referencia
// https://www.netmentor.es/entrada/tipos-valor-referencia
//
//   Tipo por VALOR (struct, record struct, int, decimal, bool, enum, ValueTuple...)
//     La variable CONTIENE los datos. Asignar = copiar los datos.
//   Tipo por REFERENCIA (class, record, string, array, interfaces, delegados...)
//     La variable contiene una REFERENCIA (dirección) a un objeto del heap. Asignar = copiar la dirección.
//
// Correcciones al artículo:
//   1. "Los structs van al stack": NO siempre. Un struct vive donde vive lo que lo contiene:
//      variable local → stack (o un registro); campo de una clase o elemento de un array → heap,
//      dentro de ese objeto. Lo que sí es cierto: un struct no es un objeto independiente en el heap.
//   2. "Menor de 16kb" y luego "16 bytes": la pauta es ~16 BYTES, y es una recomendación, no un límite.
//   3. "Usar el stack para objetos cuyo uso vaya más allá de una función": es al revés.
//      Lo que sale de la función tiene que estar en el heap; el stack se libera al salir.
//   4. Record no es solo referencia: desde C# 10 existe 'record struct' (Matricula, Neumatico).
// ============================================================================
public static class Leccion23ValorYReferencia
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 23 · Valor y referencia ===");

        Paso1AsignarCopiaOComparte();
        Paso2PasarAMetodos();
        Paso3DondeVivenLosStructs();
        Paso4StructsMutables();
        Paso5IgualdadYBoxing();
        Paso6Memoria();
    }

    // Paso 1: los dos ejemplos del artículo con tipos del proyecto.
    private static void Paso1AsignarCopiaOComparte()
    {
        Console.WriteLine("\n--- Paso 1: asignar copia (valor) o comparte (referencia) ---");

        Neumatico n1 = new(2.3m, 10);
        Neumatico n2 = n1;                       // COPIA de los datos
        n2 = n2 with { DesgastePorcentaje = 90 };
        Console.WriteLine($"struct: n1.Desgaste = {n1.DesgastePorcentaje}, n2.Desgaste = {n2.DesgastePorcentaje}");

        Coche c1 = new("Opel", "Astra", 200m, 4, 110m, "Gasolina", "Delantera");
        Coche c2 = c1;                           // copia de la REFERENCIA: un solo coche, dos variables
        c2.VelocidadActual = 120m;
        Console.WriteLine($"class:  c1.VelocidadActual = {c1.VelocidadActual} (lo cambió c2) · mismo objeto: {ReferenceEquals(c1, c2)}");

        // string es una clase... pero INMUTABLE: se comporta "como si" fuera de valor.
        string s1 = "Astra";
        string s2 = s1;
        s2 += " GTC";                            // crea un string NUEVO; s1 sigue apuntando al antiguo
        Console.WriteLine($"string: s1 = {s1}, s2 = {s2}");
    }

    // Paso 2: qué recibe un método. Por defecto SIEMPRE una copia... de lo que hay en la variable.
    private static void Paso2PasarAMetodos()
    {
        Console.WriteLine("\n--- Paso 2: pasar a métodos (valor, ref, in, out) ---");
        decimal deposito = 10m;
        Coche coche = new("Seat", "León", 230m, 4, 150m, "Gasolina", "Delantera");

        RepostarCopia(deposito);
        Console.WriteLine($"RepostarCopia(decimal): deposito sigue en {deposito}");
        RepostarRef(ref deposito);
        Console.WriteLine($"RepostarRef(ref decimal): deposito ahora {deposito}");

        // Con una clase se copia la REFERENCIA: el método puede cambiar el objeto...
        Acelerar(coche);
        Console.WriteLine($"Acelerar(Coche): VelocidadActual = {coche.VelocidadActual} (cambió el objeto)");
        // ...pero no a qué objeto apunta la variable del llamador.
        Sustituir(coche);
        Console.WriteLine($"Sustituir(Coche): sigue siendo {coche.Marca} (la variable de fuera no cambió)");
        SustituirRef(ref coche);
        Console.WriteLine($"SustituirRef(ref Coche): ahora es {coche.Marca}");

        // out: el método TIENE que asignarlo (patrón Try). in: por referencia pero de solo lectura
        // (útil para structs grandes: evita la copia y garantiza que no se modifica).
        Console.WriteLine($"MediaDesgaste(in ...): {MediaDesgaste(in coche)}%");

        static void RepostarCopia(decimal litros) => litros += 40m;
        static void RepostarRef(ref decimal litros) => litros += 40m;
        static void Acelerar(Coche c) => c.VelocidadActual = 100m;
        static void Sustituir(Coche c) => c = new Coche { Marca = "Otro" };
        static void SustituirRef(ref Coche c) => c = new Coche("Cupra", "Born", 160m, 4, 204m, "Eléctrico", "Trasera");
        static decimal MediaDesgaste(in Coche c) => (decimal)c.Neumaticos.Average(n => n.DesgastePorcentaje);
    }

    // Paso 3: un struct dentro de un array dentro de una clase.
    private static void Paso3DondeVivenLosStructs()
    {
        Console.WriteLine("\n--- Paso 3: dónde viven los structs ---");
        Coche coche = new("Toyota", "Corolla", 180m, 4, 140m, "Híbrido", "Delantera");
        coche.CambiarNeumatico(0, new Neumatico(1.6m, 85));

        // Leer un elemento da una COPIA del struct. Cambiar la copia no cambia el coche.
        Neumatico leido = coche.Neumaticos[0];
        Neumatico inflado = leido.Inflado();
        Console.WriteLine($"Copia inflada: {inflado.PresionBar} bar · en el coche sigue: {coche.Neumaticos[0].PresionBar} bar");

        coche.InflarTodos();   // escribe en el array interno: _neumaticos[i] = ...
        Console.WriteLine($"Tras InflarTodos(): {coche.Neumaticos[0]}");
        Console.WriteLine($"¿Hay que cambiar alguno? {coche.Neumaticos.Any(n => n.NecesitaCambio)}");

        Console.WriteLine($"Tamaño de Neumatico: {Unsafe.SizeOf<Neumatico>()} bytes (decimal 16 + int 4 + relleno)");
        Console.WriteLine("El array de 4 neumáticos es UN objeto del heap con los 4 valores dentro, seguidos.");
    }

    // Paso 4: por qué los structs deberían ser readonly.
    private static void Paso4StructsMutables()
    {
        Console.WriteLine("\n--- Paso 4: el peligro de los structs mutables ---");
        List<NeumaticoMutable> lista = [new() { Presion = 1.5m }];
        NeumaticoMutable[] array = [new() { Presion = 1.5m }];

        // lista[0].Presion = 2.3m;          // ❌ CS1612: lista[0] devuelve una COPIA; cambiarla no serviría
        array[0].Presion = 2.3m;            // ✅ un array da acceso DIRECTO al elemento
        Console.WriteLine($"array[0].Presion = 2.3 → {array[0].Presion}");

        // El caso que el compilador NO detecta: un método que modifica... la copia.
        NeumaticoMutable copia = lista[0];
        copia.Inflar();
        Console.WriteLine($"copia.Inflar() → copia {copia.Presion}, en la lista sigue {lista[0].Presion}");

        foreach (NeumaticoMutable n in lista)
        {
            n.Inflar();   // compila, pero infla una copia defensiva: la variable de un foreach es de solo lectura
        }
        Console.WriteLine($"Tras inflar en un foreach: {lista[0].Presion} (no cambió)");
        // Con 'readonly struct' (como Neumatico) todos estos errores son imposibles: no hay nada que mutar.
    }

    // Paso 5: igualdad y boxing.
    private static void Paso5IgualdadYBoxing()
    {
        Console.WriteLine("\n--- Paso 5: igualdad y boxing ---");

        // Igualdad: un struct compara VALORES; una clase compara REFERENCIAS (salvo que la sobrescriba).
        Console.WriteLine($"Neumatico == Neumatico (mismos datos): {new Neumatico(2.3m, 0) == Neumatico.Nuevo}");
        Coche a = new() { Marca = "Fiat" };
        Coche b = new() { Marca = "Fiat" };
        Console.WriteLine($"Coche.Equals(Coche) (mismos datos): {a.Equals(b)}");

        // Boxing: meter un struct en una variable object/interfaz crea una COPIA en el heap.
        Neumatico original = Neumatico.Nuevo;
        object caja = original;                         // box: objeto nuevo en el heap
        object otraCaja = original;                     // otra caja distinta con los mismos datos
        Neumatico sacado = (Neumatico)caja;             // unbox: copia de vuelta
        Console.WriteLine($"Boxing: dos cajas del mismo valor, ¿mismo objeto? {ReferenceEquals(caja, otraCaja)} · ¿iguales? {caja.Equals(otraCaja)} · sacado == original: {sacado == original}");
        // ReferenceEquals(caja, original) ni siquiera tiene sentido: 'original' se metería en una caja NUEVA
        // para la llamada. El analizador lo marca como error (CA2013, caso 7 del laboratorio).
        // Por eso los genéricos (lección 15) importan: List<Neumatico> guarda los valores sin cajas;
        // un ArrayList (de object) haría una caja por elemento.
    }

    // Paso 6: lo que cuesta en memoria. GC.GetAllocatedBytesForCurrentThread mide lo reservado en el heap.
    private static void Paso6Memoria()
    {
        Console.WriteLine("\n--- Paso 6: memoria reservada en el heap ---");
        const int cantidad = 10_000;

        long antes = GC.GetAllocatedBytesForCurrentThread();
        PuntoClase[] clases = new PuntoClase[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            clases[i] = new PuntoClase { X = i, Y = i };
        }
        long bytesClases = GC.GetAllocatedBytesForCurrentThread() - antes;

        antes = GC.GetAllocatedBytesForCurrentThread();
        PuntoStruct[] structs = new PuntoStruct[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            structs[i] = new PuntoStruct { X = i, Y = i };
        }
        long bytesStructs = GC.GetAllocatedBytesForCurrentThread() - antes;

        Console.WriteLine($"{cantidad} puntos (dos int) como class:  {bytesClases:N0} bytes (array de referencias + 10.000 objetos)");
        Console.WriteLine($"{cantidad} puntos (dos int) como struct: {bytesStructs:N0} bytes (un array con los datos dentro)");
        Console.WriteLine($"Por objeto de clase: 8 (cabecera) + 8 (puntero al tipo) + 8 (datos) = 24 bytes, + 8 de la referencia en el array.");
        GC.KeepAlive(clases);
        GC.KeepAlive(structs);
    }
}

// Tipos solo para la demostración.
internal struct NeumaticoMutable
{
    public decimal Presion { get; set; }

    public void Inflar() => Presion = 2.3m;
}

internal sealed class PuntoClase
{
    public int X { get; set; }
    public int Y { get; set; }
}

internal struct PuntoStruct
{
    public int X { get; set; }
    public int Y { get; set; }
}

// ============================================================================
// Laboratorio de errores (lección 23)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS1612: no se puede modificar el valor devuelto (una copia de un struct) ---
// internal static class LabValor1
// {
//     public static void Probar(List<NeumaticoMutable> lista) { lista[0].Presion = 2.3m; }
// }

// --- 2 · CS8852 / CS0200: un readonly record struct no se puede modificar ---
// internal static class LabValor2
// {
//     public static void Probar(Neumatico n) { n.PresionBar = 2.5m; }
// }
// Solución: n = n with { PresionBar = 2.5m };

// --- 3 · CS0527: un struct no puede heredar de otro struct (solo implementar interfaces) ---
// internal struct NeumaticoDeportivo : Neumatico { }

// --- 4 · CS0037: un struct no puede ser null (sin '?') ---
// internal static class LabValor4
// {
//     public static Neumatico Probar() => null;
// }
// Solución: Neumatico? (Nullable<Neumatico>, lección 11).

// --- 5 · CS8331: no se puede asignar a un parámetro 'in' ---
// internal static class LabValor5
// {
//     public static void Probar(in decimal litros) { litros = 0m; }
// }

// --- 6 · CS0177: un parámetro 'out' debe asignarse antes de salir ---
// internal static class LabValor6
// {
//     public static bool Probar(out decimal litros) { return false; }
// }

// --- 7 · CA2013: ReferenceEquals con un tipo de valor (siempre false: cada argumento va en su propia caja) ---
// internal static class LabValor7
// {
//     public static bool Probar(Neumatico n) => ReferenceEquals(n, n);
// }
// Por qué: es un aviso del analizador, error aquí por TreatWarningsAsErrors. Solución: n.Equals(otro) o ==.
