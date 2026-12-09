using System.Net;
using System.Net.Http.Json;
using AutoShop.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MySqlConnector;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 21 · La utilidad de los tests de integración
// https://www.netmentor.es/entrada/utilidad-test-integracion
//
// La tesis del artículo: hacen falta los dos. Los unitarios prueban la lógica con dobles (rápidos, sin nada
// instalado); los de integración prueban que el sistema FUNCIONA donde se ejecuta. El ejemplo del artículo, que
// aquí pasó de verdad: los unitarios pasan, se despliega, y la aplicación no tiene permiso sobre una tabla.
//
// En el proyecto:
//   database/permisos.sql          usuario autoshop_app con los permisos justos (docker-compose y los tests)
//   BaseDeDatosMySql               administra como root, pero los repositorios se prueban con autoshop_app
//   PermisosMySqlTests             lo que la aplicación NO necesita, la base de datos lo rechaza; y la lista
//                                  exacta de GRANT, para que un permiso de más tenga que explicarse
//   Despliegue/PruebasHumoApiTests pruebas de humo: en memoria por defecto, contra un entorno con AUTOSHOP_API_URL
//
// Esta demo enseña las dos cosas que en memoria siempre están bien y desplegado no: un despliegue sin los ficheros
// estáticos (paso 1) y los permisos de la base de datos (paso 2, si hay MySQL).
//
// Matices respecto al artículo:
//   - "Solo tests de integración" es tentador en un proyecto pequeño, pero un fallo dice "algo va mal", no QUÉ.
//     Aquí: 378 unitarios en menos de medio segundo y 32 de integración en segundos, cada uno con su papel.
//   - Las pruebas contra un entorno compartido deben ser de solo lectura o sin efectos (ver PruebasHumoApiTests).
// ============================================================================
public static class Avanzado21UtilidadTestsIntegracion
{
    public static async Task EjecutarAsync()
    {
        await Paso1PruebasDeHumoContraDosDespliegues();
        await Paso2PermisosDeLaBaseDeDatos();
    }

    private static async Task Paso1PruebasDeHumoContraDosDespliegues()
    {
        Console.WriteLine("\n--- Paso 1: el MISMO código, dos despliegues, las mismas pruebas de humo ---");
        string? raiz = BuscarRaizDelRepositorio();

        // Despliegue A: arrancado desde la carpeta de la consola. El código es idéntico, pero wwwroot no está.
        await VerificarDespliegueAsync("A · sin wwwroot (la carpeta de publicación no lo incluyó)", []);

        // Despliegue B: con la raíz de contenido correcta, como cuando se publica bien.
        if (raiz is not null)
        {
            await VerificarDespliegueAsync("B · con wwwroot", ["--contentRoot", Path.Combine(raiz, "src", "AutoShop.Api")]);
        }

        Console.WriteLine("Los 378 tests unitarios pasan en los dos casos: ninguno mira cómo se ha desplegado.");
    }

    private static async Task VerificarDespliegueAsync(string nombre, string[] argumentos)
    {
        await using WebApplication api = ApiTaller.Crear(argumentos, builder =>
        {
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Logging.ClearProviders();   // la demo enseña las comprobaciones, no los logs de la API
        });
        await api.StartAsync();
        using HttpClient cliente = new()
        {
            BaseAddress = new Uri(api.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>().Addresses.First()),
        };

        Console.WriteLine($"Despliegue {nombre}:");
        await ComprobarAsync("GET /  (pantalla de la sala de espera)", async () => (await cliente.GetAsync("/")).StatusCode == HttpStatusCode.OK);
        await ComprobarAsync("GET /cola", async () => await cliente.GetFromJsonAsync<string[]>("/cola") is not null);
        await ComprobarAsync("POST /inspecciones/0000-ZZZ → 404", async () =>
            (await cliente.PostAsJsonAsync("/inspecciones/0000-ZZZ", new { Email = "humo@example.com" })).StatusCode == HttpStatusCode.NotFound);
        await api.StopAsync();
    }

    private static async Task ComprobarAsync(string prueba, Func<Task<bool>> comprobacion)
    {
        bool bien;
        try
        {
            bien = await comprobacion();
        }
        catch (HttpRequestException)
        {
            bien = false;
        }

        Console.WriteLine($"  {(bien ? "✓" : "✗")} {prueba}");
    }

    private static async Task Paso2PermisosDeLaBaseDeDatos()
    {
        Console.WriteLine("\n--- Paso 2: los permisos de la base de datos ---");
        string? cadena = Environment.GetEnvironmentVariable(Avanzado06MySql.VariableConexion);
        if (string.IsNullOrWhiteSpace(cadena))
        {
            Console.WriteLine($"Sin base de datos: define {Avanzado06MySql.VariableConexion} (ver docker-compose.yml) para verlo aquí.");
            Console.WriteLine("Lo prueban siempre los tests de integración: dotnet test tests/AutoShop.IntegrationTests (con Docker).");
            return;
        }

        Console.WriteLine($"Conectado como {new MySqlConnectionStringBuilder(cadena).UserID}:");
        foreach (string sql in (string[])["SELECT COUNT(*) FROM vehiculos", "DELETE FROM inspecciones", "DROP TABLE vehiculos"])
        {
            try
            {
                await using MySqlConnection conexion = new(cadena);
                await conexion.OpenAsync();
                await using MySqlCommand comando = new(sql, conexion);
                await comando.ExecuteScalarAsync();
                Console.WriteLine($"  permitido   {sql}");
            }
            catch (MySqlException ex)
            {
                Console.WriteLine($"  RECHAZADO   {sql}  ({ex.ErrorCode})");
            }
        }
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
}

// ============================================================================
// Laboratorio de errores (avanzado 21)
// ============================================================================

// --- 1 · xUnit1041: un parámetro de constructor que nadie proporciona (falta IClassFixture<ApiObjetivo>) ---
// public sealed class PruebasHumo(ApiObjetivo api) { [Fact] public void T() { } }

// --- 2 · En ejecución, no al compilar: un fixture cuyo constructor pide algo que xUnit no sabe dar falla con
//     "Class fixture type ... had one or more unresolved constructor arguments". Por eso ApiObjetivo no recibe nada
//     y lee AUTOSHOP_API_URL en InitializeAsync.
