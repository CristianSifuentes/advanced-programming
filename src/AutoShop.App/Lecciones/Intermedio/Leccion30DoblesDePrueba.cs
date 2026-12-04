using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 30 del curso · Stub, Fake y Mock (dobles de prueba)
// https://www.netmentor.es/entrada/stub-fake-mock
//
// Un DOBLE sustituye a una dependencia real en una prueba (como un doble de cine).
// Los 5 tipos de Gerard Meszaros, de más tonto a más listo:
//
//   Dummy  se pasa porque el constructor lo pide, pero nunca se usa
//   Stub   respuestas fijas ("Buscar devuelve siempre este coche")
//   Spy    stub que además apunta lo que le hicieron, para comprobarlo después
//   Mock   se programa con expectativas y él mismo verifica las llamadas (Moq: Verify)
//   Fake   implementación que funciona de verdad, pero simplificada (en memoria, reloj manual)
//
// En el proyecto:
//   tests/AutoShop.Tests/Dobles/Dobles.cs        NotificadorDummy, RepositorioStub, NotificadorEspia, RelojFalso
//   tests/AutoShop.Tests/DoblesDePruebaTests.cs  el MISMO comportamiento probado con cada doble
//   RepositorioVehiculosEnMemoria                un fake que además usa la aplicación de verdad
//
// Matices al artículo:
//   - "Mock" es a la vez el nombre de un tipo de doble y el de la librería (Moq: Mock<T>). Un Mock<T> con
//     solo Setup/Returns es en realidad un STUB; pasa a ser mock cuando se usa Verify.
//   - La diferencia de fondo: stub/spy/fake → se comprueba el ESTADO final; mock → el COMPORTAMIENTO (las llamadas).
//   - Un fake NO "solo funciona dentro de los tests": RepositorioVehiculosEnMemoria lo usa esta consola.
// ============================================================================
public static class Leccion30DoblesDePrueba
{
    // Avanzado 07 · El servicio es asíncrono desde el curso avanzado: Ejecutar pasó a EjecutarAsync.
    public static async Task EjecutarAsync()
    {
        Console.WriteLine("\n=== Lección 30 · Stub, Fake y Mock ===");

        await Paso1DobleEsSoloUnaClase();
        Paso2RelojFalso();
        Paso3ElStubNoVeLoQueElFakeSi();
    }

    // Paso 1: un doble no tiene nada especial: es una clase que implementa la interfaz.
    private static async Task Paso1DobleEsSoloUnaClase()
    {
        Console.WriteLine("\n--- Paso 1: un doble es solo una clase ---");
        NotificadorQueApunta espia = new();
        ServicioInspeccion servicio = new(new RepositorioQueSiempreDevuelve(new Coche("Seat", "León", 220m, 4, 150m, "Diésel", "Delantera")),
                                          espia, new RelojManual(new DateTimeOffset(2026, 12, 4, 10, 0, 0, TimeSpan.Zero)));

        await servicio.InspeccionarAsync("1234 BCD", [], "ana@example.com");
        await servicio.InspeccionarAsync("5678 DFG", ["Luces"], "luis@example.com");
        await servicio.InspeccionarAsync("9999 ZZZ", ["Frenos"], "flota@example.com");

        Console.WriteLine($"Stub: las 3 matrículas \"existen\" (devuelve el mismo León para todas).");
        Console.WriteLine($"Espía: apuntó {espia.Enviados.Count} avisos (la aprobada no avisa):");
        foreach ((string destinatario, string mensaje) in espia.Enviados)
        {
            Console.WriteLine($"  {destinatario}: {mensaje}");
        }
        // El plazo sale exacto (03/01/2027) porque el reloj es un doble: no depende de cuándo se ejecute.
    }

    // Paso 2: un fake de reloj. "Esperar 45 días" en un instante.
    private static void Paso2RelojFalso()
    {
        Console.WriteLine("\n--- Paso 2: fake de TimeProvider ---");
        RelojManual reloj = new(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero));
        Moto moto = new("Honda", "CB650R", 210m, 2, 95m, "Gasolina", 649) { Reloj = reloj };

        moto.Evaluar(aprobado: true);
        Console.WriteLine($"Evaluada el {reloj.GetUtcNow():dd/MM/yyyy} · días desde la evaluación: {moto.DiasDesdeEvaluacion}");
        reloj.Avanzar(TimeSpan.FromDays(45));
        Console.WriteLine($"reloj.Avanzar(45 días) → hoy es {reloj.GetUtcNow():dd/MM/yyyy} · días: {moto.DiasDesdeEvaluacion}");
        // Sin TimeProvider (si Moto usara DateTime.Now) esto solo se podría probar esperando 45 días de verdad.
    }

    // Paso 3: cuanto más tonto el doble, menos detecta.
    private static void Paso3ElStubNoVeLoQueElFakeSi()
    {
        Console.WriteLine("\n--- Paso 3: lo que un stub no ve y un fake sí ---");
        Coche leon = new("Seat", "León", 220m, 4, 150m, "Diésel", "Delantera");
        RepositorioQueSiempreDevuelve stub = new(leon);
        RepositorioVehiculosEnMemoria fake = new();
        fake.Registrar("1234 BCD", leon);

        foreach (string busqueda in new[] { "1234-bcd", "4321 BCD" })
        {
            Console.WriteLine($"  Buscar(\"{busqueda}\") → stub: {stub.Buscar(busqueda)?.Modelo ?? "null",-5} · fake: {fake.Buscar(busqueda)?.Modelo ?? "null"}");
        }
        // Con el stub, "4321 BCD" (otra matrícula) también encuentra el León: un test con stub no habría
        // detectado el fallo de normalización de la lección 28. El fake sí: tiene comportamiento real.
        // El precio: el fake hay que mantenerlo (y probarlo). Por eso el artículo avisa: "cuidado con los fakes".
    }
}

// --- Dobles para la demostración (los de los tests están en tests/AutoShop.Tests/Dobles) ---

internal sealed class RepositorioQueSiempreDevuelve : IRepositorioVehiculos
{
    private readonly VehiculoMotorizado _vehiculo;

    public RepositorioQueSiempreDevuelve(VehiculoMotorizado vehiculo) => _vehiculo = vehiculo;

    public VehiculoMotorizado? Buscar(string matricula) => _vehiculo;

    public Task<VehiculoMotorizado?> BuscarAsync(string matricula, CancellationToken cancelacion = default) =>
        Task.FromResult(Buscar(matricula));

    public Task GuardarInspeccionAsync(string matricula, bool aprobado, DateTimeOffset fecha, CancellationToken cancelacion = default) =>
        Task.CompletedTask;
}

internal sealed class NotificadorQueApunta : INotificador
{
    public List<(string Destinatario, string Mensaje)> Enviados { get; } = [];

    public Task EnviarAsync(string destinatario, string mensaje, CancellationToken cancelacion = default)
    {
        Enviados.Add((destinatario, mensaje));
        return Task.CompletedTask;
    }
}

internal sealed class RelojManual : TimeProvider
{
    private DateTimeOffset _ahora;

    public RelojManual(DateTimeOffset inicio) => _ahora = inicio;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => _ahora;

    public void Avanzar(TimeSpan cuanto) => _ahora += cuanto;
}

// ============================================================================
// Laboratorio de errores (lección 30)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0535: un doble escrito a mano tiene que implementar TODO el contrato ---
// internal sealed class RepositorioIncompleto : IRepositorioVehiculos
// {
//     public VehiculoMotorizado? Buscar(string matricula) => null;
// }
// Por qué: falta GuardarInspeccion. Cada miembro nuevo en la interfaz obliga a tocar todos los dobles (Moq no).

// --- 2 · CS0738: devolver un tipo distinto del que pide la interfaz ---
// internal sealed class RepositorioQueDevuelveCoche : IRepositorioVehiculos
// {
//     public Coche? Buscar(string matricula) => null;
//     public void GuardarInspeccion(string matricula, bool aprobado, DateTimeOffset fecha) { }
// }

// --- 3 · CS0115: sobrescribir un método que TimeProvider no tiene ---
// internal sealed class RelojMal : TimeProvider
// {
//     public override DateTime GetNow() => DateTime.Now;
// }
// Por qué: el método virtual se llama GetUtcNow y devuelve DateTimeOffset.
