using System.Diagnostics;
using System.Globalization;
using AutoShop.Externos;
using AutoShop.Store;
using AutoShop.Store.Campanas;
using AutoShop.Store.Presupuestos;
using Microsoft.Extensions.DependencyInjection;

namespace AutoShop.Cli;

// ============================================================================
// Avanzado 18 · Native AOT. https://www.netmentor.es/entrada/native-aot-dotnet
//
// Los comandos usan el MISMO dominio que la API y la consola de lecciones: Matricula, Presupuesto, los textos
// localizados y el cliente HTTP de campañas. Lo que hace falta para que todo eso compile a nativo:
//   - AutoShop.Store y AutoShop.Externos con IsAotCompatible: el analizador avisa de lo incompatible al compilar
//     (dynamic en Reportes y FichaFabricante: ahora declarado con [RequiresDynamicCode]).
//   - JSON con generación de código (JsonCampanas, lección 13): sin ella, System.Text.Json usaría reflexión.
//   - Sin librerías de argumentos basadas en reflexión: los comandos se analizan a mano (son tres).
//
// Códigos de salida: 0 bien, 1 error de datos, 2 uso incorrecto. Los scripts que llaman a la herramienta los miran.
// ============================================================================
public static class ComandosTaller
{
    public const int Bien = 0;
    public const int ErrorDeDatos = 1;
    public const int UsoIncorrecto = 2;

    public static async Task<int> EjecutarAsync(string[] args, TextWriter salida, TextWriter errores, CancellationToken cancelacion = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        return args switch
        {
            ["matriculas", .. var resto] when resto.Length > 0 => Matriculas(resto, salida, errores),
            ["presupuesto", var vehiculo, .. var resto] => Presupuesto(vehiculo, resto, salida, errores),
            ["campanas", var marca, var modelo, "--url", var url] => await CampanasAsync(marca, modelo, url, salida, errores, cancelacion),
            ["info"] => Info(salida),
            _ => Ayuda(errores),
        };
    }

    // autoshop matriculas 1234-bcd "0000 bbc" 12A4BCD → normalizadas y ordenadas por antigüedad (lección 16).
    private static int Matriculas(string[] textos, TextWriter salida, TextWriter errores)
    {
        List<Matricula> validas = [];
        foreach (string texto in textos)
        {
            if (Matricula.TryParse(texto, null, out Matricula matricula))
            {
                validas.Add(matricula);
            }
            else
            {
                errores.WriteLine($"No válida: {texto}");
            }
        }

        foreach (Matricula matricula in validas.Order())
        {
            salida.WriteLine(matricula);
        }

        return validas.Count == textos.Length ? Bien : ErrorDeDatos;
    }

    // autoshop presupuesto "Seat León" Frenos=82.5 Aceite=27.5 --descuento 0.1 --idioma en-GB
    private static int Presupuesto(string vehiculo, string[] resto, TextWriter salida, TextWriter errores)
    {
        Presupuesto presupuesto = new() { Vehiculo = vehiculo };
        CultureInfo idioma = Store.Textos.TextosTaller.IdiomaPorDefecto;
        try
        {
            for (int i = 0; i < resto.Length; i++)
            {
                switch (resto[i])
                {
                    case "--descuento" when i + 1 < resto.Length:
                        presupuesto = presupuesto.ConDescuento(decimal.Parse(resto[++i], CultureInfo.InvariantCulture));
                        break;
                    case "--idioma" when i + 1 < resto.Length:
                        idioma = CultureInfo.GetCultureInfo(resto[++i]);
                        break;
                    case var linea when linea.Split('=', 2) is [var concepto, var importe]:
                        // Lección 14: los números de la línea de comandos son datos, no texto del usuario: invariante.
                        presupuesto = presupuesto.ConLinea(concepto, decimal.Parse(importe, CultureInfo.InvariantCulture));
                        break;
                    default:
                        errores.WriteLine($"No se entiende '{resto[i]}'. Las líneas van como Concepto=importe (con punto decimal).");
                        return UsoIncorrecto;
                }
            }
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or CultureNotFoundException)
        {
            errores.WriteLine(ex.Message);
            return ErrorDeDatos;
        }

        foreach (LineaPresupuesto linea in presupuesto.Lineas)
        {
            salida.WriteLine($"  {linea.Concepto,-24} {Store.Textos.TextosTaller.Euros(linea.Importe, idioma),12}");
        }

        salida.WriteLine(presupuesto.Resumen(idioma));
        return Bien;
    }

    // autoshop campanas Seat León --url https://campanas.example.com/v1
    // El mismo registro que en la lección 13 (IHttpClientFactory + resiliencia), dentro de un binario nativo.
    private static async Task<int> CampanasAsync(string marca, string modelo, string url, TextWriter salida, TextWriter errores, CancellationToken cancelacion)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? direccion))
        {
            errores.WriteLine($"URL no válida: {url}");
            return UsoIncorrecto;
        }

        ServiceCollection servicios = new();
        servicios.AddCatalogoCampanas(direccion);
        await using ServiceProvider contenedor = servicios.BuildServiceProvider();
        try
        {
            IReadOnlyList<CampanaRevision> campanas = await contenedor.GetRequiredService<ICatalogoCampanas>().BuscarAsync(marca, modelo, cancelacion);
            foreach (CampanaRevision campana in campanas)
            {
                salida.WriteLine($"{campana.Codigo}  {campana.Desde:yyyy-MM-dd}  {campana.Descripcion}");
            }

            salida.WriteLine($"{campanas.Count} campaña(s)");
            return Bien;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or Polly.Timeout.TimeoutRejectedException)
        {
            errores.WriteLine($"No se pudo consultar el catálogo: {ex.Message}");
            return ErrorDeDatos;
        }
    }

    // Lo que distingue una ejecución nativa: sin compilador JIT, el código ya es de la máquina.
    private static int Info(TextWriter salida)
    {
        salida.WriteLine($"Código dinámico (JIT) disponible: {System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported}");
        salida.WriteLine($"Arranque hasta aquí: {(DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds:F0} ms");
        salida.WriteLine($"Memoria de trabajo: {Environment.WorkingSet / 1024 / 1024} MB");
        return Bien;
    }

    private static int Ayuda(TextWriter errores)
    {
        errores.WriteLine("""
            Uso:
              autoshop matriculas <matrícula>...
              autoshop presupuesto <vehículo> <Concepto=importe>... [--descuento 0.1] [--idioma en-GB]
              autoshop campanas <marca> <modelo> --url <dirección del catálogo>
              autoshop info
            """);
        return UsoIncorrecto;
    }
}
