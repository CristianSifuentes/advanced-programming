using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 32 del curso · Asignación condicional nula (C# 14, .NET 10)
// https://www.netmentor.es/entrada/null-conditional-assignment
//
// Hasta C# 13, ?. y ?[] solo servían para LEER:     string? email = cliente?.Email;
// Desde C# 14 también para ESCRIBIR:               cliente?.Email = "ana@example.com";
//   equivale a:  if (cliente is not null) { cliente.Email = "ana@example.com"; }
//
// Funciona con =, con las asignaciones compuestas (+=, -=, ??=...) y con indexadores (?[i] = ...).
// No funciona con ++ ni -- (CS1059).
//
// En el proyecto (ServicioInspeccion.Inspeccionar):
//   vehiculo.Propietario?.Email ??= emailDueno;      guarda el email si hay dueño y no lo teníamos
//   vehiculo.Propietario?.AvisosRecibidos += 1;     cuenta los avisos si hay dueño
//
// El artículo es de cuando era preview. Hoy es estable: este proyecto usa .NET 11 / C# 14 sin
// <LangVersion>preview</LangVersion>.
// ============================================================================
public static class Leccion32AsignacionCondicionalNula
{
    // Avanzado 07 · El servicio es asíncrono desde el curso avanzado: Ejecutar pasó a EjecutarAsync.
    public static async Task EjecutarAsync()
    {
        Console.WriteLine("\n=== Lección 32 · Asignación condicional nula (?.=) ===");

        await Paso1EnElServicio();
        Paso2LaDerechaNoSeEvalua();
        Paso3Indexadores();
        Paso4ElCompiladorTomaNota();
    }

    // Paso 1: dos vehículos, uno con dueño y otro sin él, por el mismo código.
    private static async Task Paso1EnElServicio()
    {
        Console.WriteLine("\n--- Paso 1: en ServicioInspeccion ---");
        RepositorioVehiculosEnMemoria repositorio = new();
        Cliente lucia = new("12345678Z", "Lucía Pardo");   // sin email todavía
        Coche conDueno = new("Mazda", "CX-5", 200m, 4, 165m, "Gasolina", "Total") { Propietario = lucia };
        Coche deExposicion = new("Mazda", "MX-30", 140m, 4, 145m, "Eléctrico", "Delantera");   // Propietario = null
        repositorio.Registrar("1111 BCD", conDueno);
        repositorio.Registrar("2222 BCD", deExposicion);

        ServicioInspeccion servicio = new(repositorio, new NotificadorQueApunta(), TimeProvider.System);
        await servicio.InspeccionarAsync("1111 BCD", ["Frenos"], "lucia@example.com");
        await servicio.InspeccionarAsync("2222 BCD", ["Luces"], "comercial@example.com");   // sin dueño: ni email ni contador, y sin excepción

        Console.WriteLine($"Lucía: email {lucia.Email} · avisos {lucia.AvisosRecibidos}");
        await servicio.InspeccionarAsync("1111 BCD", ["Frenos"], "otro@example.com");
        Console.WriteLine($"Segunda inspección con otro email → sigue {lucia.Email} (??= no sobrescribe) · avisos {lucia.AvisosRecibidos}");
    }

    // Paso 2: lo que no se ve. Si la izquierda es null, la DERECHA ni siquiera se calcula.
    private static void Paso2LaDerechaNoSeEvalua()
    {
        Console.WriteLine("\n--- Paso 2: la derecha solo se evalúa si hace falta ---");
        int llamadas = 0;
        Cliente? nadie = null;
        Cliente alguien = new("87654321X", "Pablo");

        nadie?.Email = ConsultarEmail();
        Console.WriteLine($"nadie?.Email = ConsultarEmail() → llamadas: {llamadas}");
        alguien?.Email = ConsultarEmail();
        Console.WriteLine($"alguien?.Email = ConsultarEmail() → llamadas: {llamadas} · email: {alguien?.Email}");
        // (alguien?.Email y no alguien.Email: tras escribir 'alguien?.' el compilador ya no lo da por no-null. Paso 4.)
        // Es lo mismo que el 'if': el cuerpo (incluida la llamada) solo se ejecuta si no es null.
        // Ojo si ConsultarEmail tuviera un efecto que esperas siempre (guardar un log, contar...).

        string ConsultarEmail()
        {
            llamadas++;
            return "pablo@example.com";
        }
    }

    // Paso 3: también con ?[ ] (indexadores), por ejemplo un diccionario opcional.
    private static void Paso3Indexadores()
    {
        Console.WriteLine("\n--- Paso 3: con indexadores ---");
        Dictionary<string, int>? stockOpcional = null;
        stockOpcional?["PF-123"] = 10;   // no hay diccionario: no hace nada
        Console.WriteLine($"Sin diccionario: {stockOpcional?.Count.ToString() ?? "null"}");

        stockOpcional = [];
        stockOpcional?["PF-123"] = 10;
        stockOpcional?["PF-123"] += 5;
        Console.WriteLine($"Con diccionario: PF-123 = {stockOpcional?["PF-123"]}");

        // El valor de la expresión: el asignado, o null si no se asignó.
        Cliente? quizas = null;
        string? resultado = quizas?.Email = "x@example.com";
        Console.WriteLine($"(quizas?.Email = \"x@…\") vale {resultado ?? "null"}");
    }

    // Paso 4: usar ?. es una "pista" para el análisis de nulos (lección 24).
    private static void Paso4ElCompiladorTomaNota()
    {
        Console.WriteLine("\n--- Paso 4: ?. también informa al compilador ---");
        Cliente cliente = new("11111111H", "Marta");
        cliente?.Email = "marta@example.com";
        // Aunque 'cliente' no puede ser null (es Cliente, sin '?'), al escribir cliente?. el compilador
        // entiende que QUIZÁ lo sea, y a partir de aquí cliente.Email daría CS8602 (aviso → error aquí).
        // Por eso: ?. solo donde de verdad puede haber null. Donde no, el punto normal.
        Console.WriteLine($"Email: {cliente?.Email}");
    }
}

// ============================================================================
// Laboratorio de errores (lección 32)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS1059: ++ y -- no admiten ?. ---
// internal static class LabAsignacion1
// {
//     public static void Probar(Cliente? cliente) => cliente?.AvisosRecibidos++;
// }
// Por qué: el diseño de C# 14 lo excluye. Solución: cliente?.AvisosRecibidos += 1 (y desde otro ensamblado, ni eso: el set es internal).

// --- 2 · CS8602: tras usar ?. el compilador asume que puede ser null ---
// internal static class LabAsignacion2
// {
//     public static int Probar()
//     {
//         Cliente cliente = new("11111111H", "Marta");
//         cliente?.Email = "marta@example.com";
//         return cliente.Email!.Length;
//     }
// }

// --- 3 · CS0131: con ?. a la izquierda solo se puede asignar a una propiedad o indexador, no a una llamada ---
// internal static class LabAsignacion3
// {
//     public static void Probar(Coche? coche) => coche?.MostrarInformacion() = "x";
// }
