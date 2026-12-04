using System.Reflection;
using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 35 del curso · Constructores primarios (C# 12, cualquier clase o struct)
// https://www.netmentor.es/entrada/primary-constructors
//
//   public sealed class ServicioInspeccion(IRepositorioVehiculos repositorio, ...)
//   {
//       private readonly IRepositorioVehiculos _repositorio = repositorio ?? throw ...;
//   }
//
// Los parámetros están disponibles en TODA la clase: en inicializadores de campos y propiedades
// y dentro de los métodos.
//
// En el proyecto:
//   ServicioInspeccion   dependencias en campos 'private readonly _x' inicializados desde el parámetro
//   OrdenTrabajo         public Vehiculo { get; } = vehiculo ?? throw ...
//   ColaTaller           inicializadores que validan, en orden
//   RepositorioStub      (tests) parámetro capturado y usado en un método
//
// Correcciones al artículo:
//   - En una CLASE los parámetros NO son "propiedades privadas". No son propiedades de ningún tipo: son
//     parámetros. Si solo se usan en inicializadores, no queda nada de ellos en el objeto; si se usan en
//     un método, el compilador crea un campo oculto (no una propiedad). Paso 2.
//   - Ese campo oculto NO es readonly: cualquier método puede reasignarlo. Paso 3.
//   - El record de ejemplo: record ItemDto(int Id, ...) genera 'int Id { get; init; }' (el artículo pone
//     'string Id'), y además constructor, Deconstruct e igualdad por valor.
// ============================================================================
public static class Leccion35PrimaryConstructors
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 35 · Constructores primarios ===");

        Paso1RecordFrenteAClase();
        Paso2QueQuedaEnElObjeto();
        Paso3ElParametroEsMutable();
        Paso4ValidarYEncadenar();
    }

    // Paso 1: el mismo paréntesis, dos significados.
    private static void Paso1RecordFrenteAClase()
    {
        Console.WriteLine("\n--- Paso 1: record frente a clase ---");
        PiezaRecord comoRecord = new("PF-123", 34.90m);
        PiezaClase comoClase = new("PF-123", 34.90m);

        // En un record, (Referencia, Precio) crea PROPIEDADES públicas.
        Console.WriteLine($"record: comoRecord.Referencia = {comoRecord.Referencia} · ToString: {comoRecord}");
        // En una clase, (referencia, precio) son solo parámetros: desde fuera no hay nada que leer.
        Console.WriteLine($"clase:  propiedades públicas = {typeof(PiezaClase).GetProperties().Length} · comoClase.Describir() = {comoClase.Describir()}");
    }

    // Paso 2: qué guarda el compilador según CÓMO se usen los parámetros.
    private static void Paso2QueQuedaEnElObjeto()
    {
        Console.WriteLine("\n--- Paso 2: qué queda guardado en el objeto ---");
        Mostrar(typeof(ServicioInspeccion), "parámetros usados solo en inicializadores");
        Mostrar(typeof(PiezaClase), "parámetros usados en un método");

        static void Mostrar(Type tipo, string caso)
        {
            IEnumerable<string> campos = tipo.GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
                .Select(c => $"{c.Name}{(c.IsInitOnly ? " (readonly)" : "")}");
            Console.WriteLine($"  {tipo.Name} ({caso}): {string.Join(", ", campos)}");
        }
        // En ServicioInspeccion solo están los tres campos que escribimos (readonly). En PiezaClase el
        // compilador creó <referencia>P y <precio>P: nombres imposibles en C#, y SIN readonly.
    }

    // Paso 3: el parámetro capturado se puede reasignar. Con un campo readonly, no.
    private static void Paso3ElParametroEsMutable()
    {
        Console.WriteLine("\n--- Paso 3: el parámetro capturado es mutable ---");
        PiezaClase pieza = new("PF-123", 34.90m);
        pieza.AplicarDescuento(0.10m);   // dentro hace 'precio *= ...': reasigna el parámetro capturado
        Console.WriteLine($"Tras AplicarDescuento(10 %): {pieza.Describir()}");
        // Puede ser justo lo que se quiere (un estado interno), pero en un SERVICIO no: nadie debería
        // poder hacer 'repositorio = null'. De ahí el patrón de ServicioInspeccion: campo readonly + _nombre.
        // (Hay una propuesta para escribir 'readonly' en el parámetro; hoy no existe.)
    }

    // Paso 4: validación y otros constructores.
    private static void Paso4ValidarYEncadenar()
    {
        Console.WriteLine("\n--- Paso 4: validar y encadenar ---");
        try
        {
            _ = new ColaTaller(0);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine($"new ColaTaller(0) → ArgumentOutOfRangeException ({ex.ParamName}): valida el inicializador, no hay cuerpo");
        }

        // Un constructor adicional tiene que llamar al primario con : this(...) (CS8862 si no).
        PiezaClase sinPrecio = new("FA-900");
        Console.WriteLine($"Constructor extra que encadena con : this(...): {sinPrecio.Describir()}");
    }
}

public sealed record PiezaRecord(string Referencia, decimal Precio);

public sealed class PiezaClase(string referencia, decimal precio)
{
    // Constructor adicional: obligado a pasar por el primario.
    public PiezaClase(string referencia) : this(referencia, 0m)
    {
    }

    public string Describir() => $"{referencia} a {precio:F2} €";

    public void AplicarDescuento(decimal porcentaje) => precio *= 1 - porcentaje;
}

// ============================================================================
// Laboratorio de errores (lección 35)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS1061: en una clase, los parámetros no son propiedades (no hay nada público) ---
// internal static class LabPrimario1
// {
//     public static string Probar(PiezaClase pieza) => pieza.referencia;
// }

// --- 2 · CS8862: otro constructor debe encadenar con el primario ---
// internal sealed class LabPrimario2(string referencia)
// {
//     public LabPrimario2() { }
//     public string Ref => referencia;
// }

// --- 3 · CS9124: el parámetro inicializa un miembro Y además se captura (dos copias) ---
// internal sealed class LabPrimario3(decimal precio)
// {
//     public decimal Precio { get; set; } = precio;
//     public decimal ConIva() => precio * 1.21m;
// }
// Por qué: Precio y el 'precio' capturado empiezan iguales pero pueden separarse; ConIva usaría el viejo.

// --- 4 · CS0236: un inicializador no puede leer otro miembro de instancia ---
// internal sealed class LabPrimario4(int plazas)
// {
//     public int Plazas { get; } = plazas;
//     private readonly int[] _huecos = new int[Plazas];
// }
// Solución: usar el parámetro (new int[plazas]), como hace ColaTaller.
