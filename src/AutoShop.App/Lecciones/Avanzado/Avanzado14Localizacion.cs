using System.Globalization;
using AutoShop.Store;
using AutoShop.Store.Presupuestos;
using AutoShop.Store.Textos;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 14 · Localización e idiomas en .NET
// https://www.netmentor.es/entrada/localizacion-idiomas-dotnet
//
// En el proyecto:
//   Directory.Build.props        InvariantGlobalization pasa a false: sin datos de culturas no hay localización
//   Store/Textos/Mensajes*.resx  textos neutros (español) + satélites en inglés y portugués; clase generada al compilar
//   TextosTaller                 formatea con el idioma del DESTINATARIO; Euros() mantiene la moneda del importe
//   Cliente.Idioma               se guarda en MySQL (clientes.idioma) como nombre de cultura
//   ServicioInspeccion / ServicioCampanas / Presupuesto.Resumen   avisos y totales en el idioma del cliente
//   Pieza.Describir              recibe la cultura: el test fallaba en máquinas alemanas o turcas
//
// Matices respecto al artículo:
//   - El artículo localiza una API según la cabecera Accept-Language (la cultura de la PETICIÓN). En un taller
//     muchos textos no responden a una petición: un aviso por correo va en el idioma del cliente que lo recibe,
//     se genere desde donde se genere.
//   - Los tests deben dar lo mismo en cualquier máquina: con una interpolación "$"{fecha:dd/MM/yyyy}"" sin cultura,
//     cuatro tests del proyecto fallaban con LC_ALL=de_DE (la '/' de un formato es "el separador de la cultura").
//   - Si el proyecto se actualizó desde una base de datos ya creada: docker compose down -v (o añadir la columna).
// ============================================================================
public static class Avanzado14Localizacion
{
    private static readonly string[] Culturas = ["es-ES", "en-US", "en-GB", "pt-PT", "de-DE", "ja-JP"];

    public static async Task EjecutarAsync()
    {
        Paso1MismoDatoDistintaCultura();
        Paso2ParsearSinCultura();
        Paso3LaIdelTurco();
        await Paso4AvisosEnElIdiomaDelCliente();
        Paso5LaMonedaEsDelImporte();
    }

    private static void Paso1MismoDatoDistintaCultura()
    {
        Console.WriteLine("\n--- Paso 1: el mismo dato en distintas culturas ---");
        Console.WriteLine($"Este proceso: CurrentCulture = {CultureInfo.CurrentCulture.Name} (formatos) · CurrentUICulture = {CultureInfo.CurrentUICulture.Name} (textos)");
        DateTime fecha = new(2027, 1, 3, 17, 30, 0);
        foreach (string nombre in Culturas)
        {
            CultureInfo cultura = CultureInfo.GetCultureInfo(nombre);
            Console.WriteLine(string.Create(cultura, $"  {nombre,-6} {fecha,-12:d} {fecha,-9:t} {1234.5m,10:N2}  {fecha:dddd}"));
        }
    }

    // Paso 2: datos que vienen de un fichero o de una API se parsean con InvariantCulture, no con la de la máquina.
    private static void Paso2ParsearSinCultura()
    {
        Console.WriteLine("\n--- Paso 2: parsear sin decir la cultura ---");
        const string PotenciaEnCsv = "150.5";   // un CSV o un JSON siempre usan el punto
        decimal espana = decimal.Parse(PotenciaEnCsv, CultureInfo.GetCultureInfo("es-ES"));
        decimal bien = decimal.Parse(PotenciaEnCsv, CultureInfo.InvariantCulture);
        Console.WriteLine($"decimal.Parse(\"150.5\") en es-ES = {espana.ToString(CultureInfo.InvariantCulture)} hp (¡el punto es el separador de MILES!)");
        Console.WriteLine($"Con InvariantCulture = {bien.ToString(CultureInfo.InvariantCulture)} hp");
        Console.WriteLine("Regla: InvariantCulture para datos entre máquinas; la cultura del usuario solo para lo que escribe o lee él.");
    }

    // Paso 3: comparar o normalizar con la cultura del hilo da sorpresas. Por eso Matricula y Cliente usan
    // ToUpperInvariant y las búsquedas StringComparison.OrdinalIgnoreCase.
    private static void Paso3LaIdelTurco()
    {
        Console.WriteLine("\n--- Paso 3: la 'i' del turco ---");
        CultureInfo turco = CultureInfo.GetCultureInfo("tr-TR");
        string marca = "fiat";
        Console.WriteLine($"\"fiat\".ToUpper(tr-TR) = {marca.ToUpper(turco)} · ¿igual a \"FIAT\"? {marca.ToUpper(turco) == "FIAT"}");
        Console.WriteLine($"\"fiat\".ToUpperInvariant() = {marca.ToUpperInvariant()} · OrdinalIgnoreCase: {string.Equals(marca, "FIAT", StringComparison.OrdinalIgnoreCase)}");
    }

    private static async Task Paso4AvisosEnElIdiomaDelCliente()
    {
        Console.WriteLine("\n--- Paso 4: cada aviso en el idioma de quien lo recibe ---");
        (string Matricula, string Nombre, string Idioma)[] clientes =
        [
            ("1111 BCD", "Ana", "es-ES"),
            ("2222 BCD", "John", "en-US"),
            ("3333 BCD", "Joana", "pt-BR"),   // sin recursos pt-BR: usa los de "pt"
            ("4444 BCD", "Jürgen", "de-DE"),  // sin recursos alemanes: texto neutro (español), fecha alemana
        ];

        RepositorioVehiculosEnMemoria repositorio = new();
        foreach ((string matricula, string nombre, string idioma) in clientes)
        {
            repositorio.Registrar(matricula, new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera")
            {
                Propietario = new Cliente($"{matricula[..4]}0000Z", nombre, $"{nombre.ToLowerInvariant()}@example.com") { Idioma = CultureInfo.GetCultureInfo(idioma) },
            });
        }

        ServicioInspeccion servicio = new(repositorio, new NotificadorConsola(), TimeProvider.System);
        foreach ((string matricula, string nombre, _) in clientes)
        {
            await servicio.InspeccionarAsync(matricula, ["Frenos"], $"{nombre.ToLowerInvariant()}@example.com");
        }
    }

    private static void Paso5LaMonedaEsDelImporte()
    {
        Console.WriteLine("\n--- Paso 5: euros para todos ---");
        Presupuesto presupuesto = new Presupuesto { Vehiculo = "Seat León" }.ConLinea("Embrague", 1180m).ConLinea("Aceite", 54.5m);
        foreach (string nombre in new[] { "es-ES", "en-GB", "en-US", "pt-PT" })
        {
            CultureInfo cultura = CultureInfo.GetCultureInfo(nombre);
            Console.WriteLine($"  {nombre,-6} {presupuesto.Resumen(cultura),-45} (con :C sería {presupuesto.Total.ToString("C", cultura)})");
        }
    }

    private sealed class NotificadorConsola : INotificador
    {
        public Task EnviarAsync(string destinatario, string mensaje, CancellationToken cancelacion = default)
        {
            Console.WriteLine($"  [{destinatario}] {mensaje}");
            return Task.CompletedTask;
        }
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 14)
// ============================================================================

// --- 1 · CS0122: la clase generada Mensajes es internal: fuera de AutoShop.Store no se ve ---
// string texto = AutoShop.Store.Textos.Mensajes.Saludo;
// Es a propósito: los demás proyectos piden textos ya formateados a TextosTaller, con el idioma del cliente.
// (Dentro de AutoShop.Store, una clave que no está en el .resx da CS0117: por eso nameof(Mensajes.X).)

// --- 2 · CS0200: CultureInfo.InvariantCulture no se puede reasignar; la del hilo sí (CurrentCulture tiene set) ---
// CultureInfo.InvariantCulture = CultureInfo.GetCultureInfo("es-ES");

// --- 3 · En ejecución, con InvariantGlobalization=true: CultureNotFoundException al pedir "es-ES" ---
// (O, con PredefinedCulturesOnly=false, todas las culturas formatean como la invariante: localizar no sirve de nada.)
