using System.Reflection;
using AutoShop.Store;
using AutoShop.Store.Extensions;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 33 del curso · Extension members (C# 14)
// https://www.netmentor.es/entrada/extension-members-csharp
//
// Antes (C# 3): solo MÉTODOS de extensión, con 'this' en el primer parámetro.
//   public static bool EsDeportivo(this Vehiculo v) => ...;
// C# 14: un bloque 'extension(Receptor nombre) { ... }' dentro de una clase static, que admite:
//   métodos · PROPIEDADES · miembros ESTÁTICOS (Tipo.Miembro) · OPERADORES
//
// En el proyecto:
//   EquipamientoExtensions   migrado al bloque: Cantidad y EsValido pasan a ser PROPIEDADES,
//                            Equipamiento.ExtrasDisponibles (estático) y el operador +
//   FlotaExtensions          bloques genéricos con restricción: EstaVacia, PotenciaTotal, DeLaMarca
//   VehiculoExtensions       se queda con la sintaxis antigua a propósito (paso 5)
//
// El artículo es de la época de la preview; hoy (C# 14, .NET 10+) es estable.
// ============================================================================
public static class Leccion33ExtensionMembers
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 33 · Extension members ===");

        Paso1PropiedadesDeExtension();
        Paso2MiembrosEstaticosYOperadores();
        Paso3Genericos();
        Paso4PorDentro();
        Paso5MigrarONo();
    }

    // Paso 1: propiedades de extensión. Algo que antes solo podía ser un método.
    private static void Paso1PropiedadesDeExtension()
    {
        Console.WriteLine("\n--- Paso 1: propiedades de extensión ---");
        Coche coche = new("Cupra", "Formentor", 238m, 4, 310m, "Gasolina", "Total");
        coche.Equipar(Equipamiento.PackTecnologia | Equipamiento.TechoSolar);

        // Lección 31: coche.Equipamiento.Cantidad()  →  ahora: coche.Equipamiento.Cantidad
        Console.WriteLine($"Extras: {coche.Equipamiento.Cantidad} · ¿válido? {coche.Equipamiento.EsValido} · sueltos: {string.Join(", ", coche.Equipamiento.Extras)}");
        // Los métodos con parámetros siguen siendo métodos:
        Console.WriteLine($"TieneTodo(PackTecnologia): {coche.Equipamiento.TieneTodo(Equipamiento.PackTecnologia)}");
        // Una propiedad de extensión es de solo cálculo: no puede guardar estado (no hay campo donde guardarlo).
    }

    // Paso 2: miembros estáticos y operadores, sobre un enum que no puede tener miembros propios.
    private static void Paso2MiembrosEstaticosYOperadores()
    {
        Console.WriteLine("\n--- Paso 2: miembros estáticos y operadores ---");
        // Como si el enum tuviera una propiedad estática:
        Console.WriteLine($"Equipamiento.ExtrasDisponibles: {Equipamiento.ExtrasDisponibles.Count} extras");

        // Operador de extensión + (C# no define E + E para enums):
        Equipamiento pedido = Equipamiento.Navegador + Equipamiento.ControlCrucero + Equipamiento.AireAcondicionado;
        Console.WriteLine($"Navegador + ControlCrucero + Aire = {pedido}");
    }

    // Paso 3: un bloque genérico. Mismo receptor y mismas restricciones para todo lo de dentro.
    private static void Paso3Genericos()
    {
        Console.WriteLine("\n--- Paso 3: bloques genéricos con restricción ---");
        List<Moto> motos =
        [
            new("BMW", "S 1000 RR", 303m, 2, 210m, "Gasolina", 999),
            new("BMW", "R 12", 200m, 2, 95m, "Gasolina", 1170),
            new("Kawasaki", "Z900", 240m, 2, 125m, "Gasolina", 948),
        ];
        motos[2].Arrancar();

        IEnumerable<Moto> bmw = motos.DeLaMarca("bmw");   // IEnumerable<Moto>: se puede usar Cilindrada sin cast
        Console.WriteLine($"BMW: {string.Join(", ", bmw.Select(m => $"{m.Modelo} {m.Cilindrada} cc"))}");
        Console.WriteLine($"Velocidad máxima media: {motos.VelocidadMaximaMedia:F1} · potencia total: {motos.PotenciaTotal} hp · encendidas: {motos.Encendidos}");
        Console.WriteLine($"¿Vacía? {motos.EstaVacia} · ¿ninguna Ducati? {motos.DeLaMarca("Ducati").EstaVacia}");
        // List<string> no cumple 'where TVehiculo : Vehiculo': no tiene EstaVacia (laboratorio, caso 1).
    }

    // Paso 4: por dentro siguen siendo métodos estáticos normales.
    private static void Paso4PorDentro()
    {
        Console.WriteLine("\n--- Paso 4: por dentro ---");
        // Una propiedad de extensión se compila como un método estático get_Nombre(receptor).
        IEnumerable<string> metodos = typeof(EquipamientoExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Select(m => $"{m.Name}({string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name))})");
        Console.WriteLine($"Métodos de EquipamientoExtensions: {string.Join(" · ", metodos)}");
        // Por eso la llamada "a la antigua" sigue funcionando (compatibilidad binaria y de código):
        Console.WriteLine($"EquipamientoExtensions.TieneTodo(e, pack) → {EquipamientoExtensions.TieneTodo(Equipamiento.PackConfort, Equipamiento.ControlCrucero)}");

        // Trampa: un operador de extensión NUNCA gana a uno que ya existe. Los enums ya tienen
        // E - E (resta los NÚMEROS y devuelve int), así que un 'operator -' de extensión se ignora sin aviso.
        Equipamiento soloAire = Equipamiento.AireAcondicionado;
        #pragma warning disable IDE0008 // Avanzado 20: la lección enseña qué tipo infiere var
        var resta = soloAire - Equipamiento.TechoSolar;   // 1 - 32: el '-' predefinido, no RestaDeExtras
        #pragma warning restore IDE0008
        // 1 - 32 en ushort da la vuelta: 65.536 - 31 = 65.505.
        Console.WriteLine($"Aire - TechoSolar con un 'operator -' de extensión declarado → {resta} ({resta.GetType().Name}): ganó el predefinido");
        Console.WriteLine($"Lo que se quería (quitar bits): {soloAire & ~Equipamiento.TechoSolar}");
    }

    // Paso 5: ¿migrar los métodos de extensión antiguos? El artículo dice que no hace falta, y es así.
    private static void Paso5MigrarONo()
    {
        Console.WriteLine("\n--- Paso 5: ¿migrar? ---");
        Coche coche = new("Porsche", "911", 293m, 4, 385m, "Gasolina", "Trasera");
        // VehiculoExtensions (lección 10) sigue con 'this': lo usan lecciones anteriores tal cual, y pasar
        // EsDeportivo() a propiedad obligaría a cambiar TODAS las llamadas (v.EsDeportivo() → v.EsDeportivo).
        Console.WriteLine($"Antiguo y nuevo conviven: {coche.EsDeportivo()} (método this) · {new[] { coche }.EstaVacia} (propiedad de bloque)");
        // Regla práctica: lo nuevo, con bloques; lo viejo, se migra solo si se gana algo (una propiedad
        // o un miembro estático) y en el mismo cambio que todas sus llamadas.
    }
}

// Solo para el paso 4: este operador existe, compila... y nunca se usa.
internal static class RestaDeExtras
{
    extension(Equipamiento)
    {
        public static Equipamiento operator -(Equipamiento izquierda, Equipamiento derecha) => izquierda & ~derecha;
    }
}

// ============================================================================
// Laboratorio de errores (lección 33)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0311: el receptor no cumple la restricción del bloque genérico ---
// internal static class LabExtension1
// {
//     public static bool Probar(List<string> marcas) => marcas.EstaVacia;
// }
// Por qué: el compilador encuentra EstaVacia, deduce TVehiculo = string y ve que string no es un Vehiculo.

// --- 2 · CS1061: una propiedad de extensión no se llama con () ---
// internal static class LabExtension2
// {
//     public static int Probar(Equipamiento e) => e.Cantidad();
// }
// Por qué: en la lección 31 era un método; al pasarlo a propiedad, Cantidad() ya no existe y cada llamada antigua deja de compilar.
// (Con una propiedad declarada en el propio tipo el error sería CS1955.)

// --- 3 · CS0176: un miembro estático de extensión se usa con el TIPO, no con un valor ---
// internal static class LabExtension3
// {
//     public static int Probar(Equipamiento e) => e.ExtrasDisponibles.Count;
// }

// --- 4 · CS9282: un bloque extension no puede tener campos (ni propiedades automáticas) ---
// internal static class LabExtension4
// {
//     extension(Coche coche)
//     {
//         public int Visitas { get; set; }
//     }
// }
// Por qué: no hay dónde guardar el valor; la extensión no añade memoria al objeto.

// --- 5 · CS9283: los bloques extension solo van en clases static no genéricas de primer nivel ---
// internal class LabExtension5
// {
//     extension(Coche coche)
//     {
//         public bool EsCaro => coche.PotenciaMotor > 300m;
//     }
// }
