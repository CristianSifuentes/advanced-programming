using System.Reflection;
using System.Runtime.Versioning;
using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 36 del curso · Central Package Management y ficheros Directory.*
// https://www.netmentor.es/entrada/cpm-dotnet
//
// Tres ficheros en la raíz del repositorio que MSBuild/NuGet aplican a TODOS los proyectos de debajo:
//
//   Directory.Build.props     propiedades comunes (net11.0, Nullable, TreatWarningsAsErrors...)   desde la lección 1
//   Directory.Packages.props  versiones de los paquetes NuGet (CPM)                                esta lección
//   Directory.Build.targets   pasos y metadatos que necesitan ver el proyecto ya terminado         esta lección
//
// Antes, tests/AutoShop.Tests/AutoShop.Tests.csproj tenía  <PackageReference Include="Moq" Version="4.21.0" />
// Ahora:                                                    <PackageReference Include="Moq" />
// y la versión vive en Directory.Packages.props:            <PackageVersion Include="Moq" Version="4.21.0" />
//
// Esta lección es de configuración de compilación, no de C#: lo que se ejecuta aquí es la PRUEBA de que esa
// configuración llega al binario (Directory.Build.targets la graba como [assembly: AssemblyMetadata]).
// ============================================================================
public static class Leccion36CentralPackageManagement
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 36 · Central Package Management ===");

        Paso1LoQueLlegaAlBinario();
        Paso2ReglasDeCpm();
    }

    // Paso 1: leer con reflexión los metadatos que añadió Directory.Build.targets.
    private static void Paso1LoQueLlegaAlBinario()
    {
        Console.WriteLine("\n--- Paso 1: la configuración común, leída del ensamblado ---");
        foreach (Assembly ensamblado in new[] { typeof(Leccion36CentralPackageManagement).Assembly, typeof(Vehiculo).Assembly })
        {
            string framework = ensamblado.GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName ?? "?";
            Console.WriteLine($"  {ensamblado.GetName().Name} ({framework})");
            foreach (AssemblyMetadataAttribute dato in ensamblado.GetCustomAttributes<AssemblyMetadataAttribute>()
                         .Where(a => a.Key.StartsWith("Compilacion.", StringComparison.Ordinal)))
            {
                Console.WriteLine($"    {dato.Key["Compilacion.".Length..],-22} {(string.IsNullOrEmpty(dato.Value) ? "(la decide el SDK)" : dato.Value)}");
            }
        }
        // Los dos proyectos tienen lo mismo sin repetirlo en sus .csproj. Y "PaquetesCentrales" sale también en
        // AutoShop.App y AutoShop.Store, que no usan ningún paquete: Directory.Packages.props se importa en
        // todos; lo que cada proyecto USA lo dice su PackageReference.
        // Para ver qué paquete usa cada proyecto y con qué versión: dotnet msbuild tests/AutoShop.Tests -t:ListarPaquetes
    }

    // Paso 2: lo que CPM obliga y lo que permite.
    private static void Paso2ReglasDeCpm()
    {
        Console.WriteLine("\n--- Paso 2: reglas de CPM ---");
        string[] reglas =
        [
            "PackageReference CON Version en un proyecto con CPM activo → error NU1008 al restaurar",
            "PackageReference de un paquete sin PackageVersion → error NU1010",
            "Excepción puntual para un proyecto: <PackageReference Include=\"Moq\" VersionOverride=\"4.20.72\" />",
            "Paquete para TODOS los proyectos (p. ej. un analizador): <GlobalPackageReference Include=\"...\" Version=\"...\" />",
            "Fijar una dependencia transitiva: CentralPackageTransitivePinningEnabled + su PackageVersion",
        ];
        foreach (string regla in reglas)
        {
            Console.WriteLine($"  · {regla}");
        }
        // Matiz al artículo: el atributo es VersionOverride (con V mayúscula, como todas las propiedades de MSBuild);
        // MSBuild no distingue mayúsculas en los nombres, pero la documentación y los IDE lo escriben así.
    }
}

// ============================================================================
// Laboratorio (lección 36)
// Aquí los errores no son de C#: salen al RESTAURAR (dotnet restore / dotnet build). Códigos comprobados.
// Cada caso se prueba editando un fichero de proyecto, no descomentando código:
// ============================================================================
//
// --- 1 · NU1008: poner Version en un PackageReference con CPM activo ---
//   En tests/AutoShop.Tests/AutoShop.Tests.csproj:  <PackageReference Include="Moq" Version="4.21.0" />
//
// --- 2 · NU1010: usar un paquete que no tiene PackageVersion ---
//   En tests/AutoShop.Tests/AutoShop.Tests.csproj:  <PackageReference Include="NSubstitute" />
//
// --- 3 · NU1011: un PackageVersion con versión flotante ---
//   En Directory.Packages.props:  <PackageVersion Include="Moq" Version="4.*" />
//   Por qué: CPM exige versiones exactas; las flotantes harían que cada máquina restaurara algo distinto.
