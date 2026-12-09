using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using AutoShop.Cli;
using AutoShop.Externos;
using AutoShop.Store.Campanas;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 18 · Native AOT en .NET
// https://www.netmentor.es/entrada/native-aot-dotnet
//
// Normalmente .NET compila a IL y el JIT lo traduce a código máquina AL EJECUTAR. Con Native AOT esa traducción
// se hace AL PUBLICAR: sale un ejecutable nativo, sin runtime instalado, con arranque de milisegundos y poca
// memoria. El precio: no se puede generar código al ejecutar, y la reflexión solo ve lo que el compilador conservó.
//
// En el proyecto:
//   AutoShop.Cli                     herramienta 'autoshop' con PublishAot (matrículas, presupuestos, campañas)
//   Store y Externos                 IsAotCompatible: los analizadores IL2xxx/IL3xxx avisan AL COMPILAR
//   Reportes / FichaFabricante       usan dynamic: ahora lo DECLARAN con [RequiresDynamicCode]
//   JsonCampanas (lección 13)        JSON con generación de código: funciona igual con y sin AOT
//   NativeAotTests                   los comandos se prueban como código normal
//
// Matices respecto al artículo:
//   - La API (AutoShop.Api) NO se publica en AOT: usa SignalR con hubs tipados y el cliente MySQL usa reflexión.
//     AOT es una decisión por ejecutable, no por solución; las librerías solo tienen que ser compatibles.
//   - Lo importante no es el binario sino los ANALIZADORES: un aviso de AOT ignorado es un fallo en producción.
//   - Un binario por plataforma: publicar en macOS produce un ejecutable de macOS (osx-arm64 aquí).
// ============================================================================
public static class Avanzado18NativeAot
{
    public static async Task EjecutarAsync()
    {
        Paso1ConJitYSinJit();
        await Paso2LosComandosSonCodigoNormal();
        await Paso3ArranqueNativoFrenteAJit();
        Paso4JsonSinReflexion();
    }

    private static void Paso1ConJitYSinJit()
    {
        Console.WriteLine("\n--- Paso 1: esta consola usa JIT; el binario autoshop no ---");
        Console.WriteLine($"Consola de lecciones · código dinámico disponible: {RuntimeFeature.IsDynamicCodeSupported}");
        Console.WriteLine("Binario autoshop        · código dinámico disponible: False (compruébalo con 'autoshop info')");
    }

    private static async Task Paso2LosComandosSonCodigoNormal()
    {
        Console.WriteLine("\n--- Paso 2: los mismos comandos, llamados como código (así se prueban) ---");
        await ComandosTaller.EjecutarAsync(["matriculas", "1234-bcd", "0000 bbc", "9999BBB"], Console.Out, Console.Out);
        await ComandosTaller.EjecutarAsync(["presupuesto", "Seat León", "Frenos=82.5", "Aceite=27.5", "--descuento", "0.1", "--idioma", "pt-PT"], Console.Out, Console.Out);
    }

    private static async Task Paso3ArranqueNativoFrenteAJit()
    {
        Console.WriteLine("\n--- Paso 3: arranque del binario nativo frente al mismo programa con JIT ---");
        string? raiz = BuscarRaizDelRepositorio();
        string? nativo = raiz is null ? null : Directory.EnumerateFiles(Path.Combine(raiz, "src", "AutoShop.Cli", "bin", "Release"), "autoshop", SearchOption.AllDirectories)
            .FirstOrDefault(r => r.Contains($"{Path.DirectorySeparatorChar}publish{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
        if (nativo is null)
        {
            Console.WriteLine("No está publicado. Ejecuta:  dotnet publish src/AutoShop.Cli -c Release   y vuelve a esta lección.");
            return;
        }

        // El mismo autoshop.dll que acaba de usar el paso 2, lanzado con 'dotnet' (JIT).
        string dll = typeof(ComandosTaller).Assembly.Location;
        Console.WriteLine($"Nativo: {await MedirAsync(nativo, "info"),6:F0} ms   ({new FileInfo(nativo).Length / 1024 / 1024} MB, sin .NET instalado)");
        Console.WriteLine($"JIT:    {await MedirAsync("dotnet", $"\"{dll}\" info"),6:F0} ms   (necesita el runtime de .NET)");
    }

    private static async Task<double> MedirAsync(string programa, string argumentos)
    {
        double mejor = double.MaxValue;
        for (int i = 0; i < 3; i++) // la primera ejecución calienta la caché de disco: nos quedamos con la mejor
        {
            Stopwatch reloj = Stopwatch.StartNew();
            using Process proceso = Process.Start(new ProcessStartInfo(programa, argumentos) { RedirectStandardOutput = true })!;
            await proceso.StandardOutput.ReadToEndAsync();
            await proceso.WaitForExitAsync();
            mejor = Math.Min(mejor, reloj.Elapsed.TotalMilliseconds);
        }

        return mejor;
    }

    private static string? BuscarRaizDelRepositorio()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "AutoShop.slnx")))
            {
                return dir.FullName;
            }
        }

        return null;
    }

    private static void Paso4JsonSinReflexion()
    {
        Console.WriteLine("\n--- Paso 4: JSON con generación de código (lo que hace posible AOT) ---");
        CampanaRevision[] campanas = [new("RC-24-031", "Seat", "León", "Revisión del airbag", new DateOnly(2024, 3, 1))];
        // JsonCampanas.Default.CampanaRevisionArray: el serializador lo escribió el generador AL COMPILAR.
        string json = JsonSerializer.Serialize(campanas, JsonCampanas.Default.CampanaRevisionArray);
        Console.WriteLine(json);
        Console.WriteLine($"Reflexión de System.Text.Json activa en esta consola: {JsonSerializer.IsReflectionEnabledByDefault} (en el binario AOT: False)");
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 18)
// Estos avisos salen en un proyecto con IsAotCompatible (o PublishAot). Con TreatWarningsAsErrors, son errores.
// ============================================================================

// --- 1 · IL2026 + IL3050: serializar sin contexto de generación usa reflexión ---
// string json = JsonSerializer.Serialize(campana);
// (Solución: JsonSerializer.Serialize(campana, JsonCampanas.Default.CampanaRevision).)

// --- 2 · IL2070: GetMethod sobre un Type del que el recortador no sabe qué miembros conservar ---
// static object? Buscar(Type tipo) => tipo.GetMethod("Describir");
// (Solución: [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] Type tipo.)

// --- 3 · IL2057: Type.GetType con un nombre que no se conoce al compilar ---
// static Type? Cargar(string nombre) => Type.GetType(nombre);

// --- 4 · IL3050: generar código al ejecutar (Reflection.Emit, dynamic, DynamicObject) ---
// AssemblyBuilder.DefineDynamicAssembly(new("x"), AssemblyBuilderAccess.Run);
