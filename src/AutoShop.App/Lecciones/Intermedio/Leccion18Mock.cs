using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 18 del curso · Mock en tests unitarios
// https://www.netmentor.es/entrada/mock-unit-test-csharp
//
// Los mocks viven en los TESTS: tests/AutoShop.Tests/ServicioInspeccionTests.cs (Moq).
// Aquí se ve la otra cara: el MISMO ServicioInspeccion funcionando con dependencias "de verdad",
// y un mock escrito a mano para entender qué automatiza Moq.
//
// La idea clave es el diseño, no la librería:
//   ServicioInspeccion no crea sus dependencias (no hace new RepositorioSql()); las RECIBE.
//   Quien lo construye decide cuáles: la App le pasa las reales; un test, las simuladas.
// ============================================================================
public static class Leccion18Mock
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 18 · Mock ===");

        Paso1DependenciasReales();
        Paso2MockAMano();
    }

    // Paso 1: la aplicación "real" compone el servicio con implementaciones reales.
    private static void Paso1DependenciasReales()
    {
        Console.WriteLine("\n--- Paso 1: el servicio con dependencias reales ---");
        RepositorioVehiculosEnMemoria repositorio = new();
        repositorio.Registrar("1234BCD", new Moto("Ducati", "Monster", 250m, 2, 111m, "Gasolina", 937));
        repositorio.Registrar("5678DFG", new Coche("Seat", "Ibiza", 190m, 4, 95m, "Gasolina", "Delantera"));

        ServicioInspeccion servicio = new(repositorio, new NotificadorConsola(), TimeProvider.System);

        servicio.Inspeccionar("1234BCD", [], "ana@example.com");
        servicio.Inspeccionar("5678DFG", ["Frenos"], "luis@example.com");

        Console.WriteLine($"Historial guardado: {string.Join(" | ", repositorio.Historial)}");
    }

    // Paso 2: lo que Moq genera en ejecución, escrito a mano.
    private static void Paso2MockAMano()
    {
        Console.WriteLine("\n--- Paso 2: un mock escrito a mano ---");

        // Un repositorio que devuelve lo que le digamos (Setup/Returns) y apunta lo que le piden (Verify).
        RepositorioQueRecuerda repositorio = new() { Devolver = new Camion("MAN", "TGX", 110m, 540m, "Diésel", 10000m, 3) };
        NotificadorQueRecuerda notificador = new();
        RelojFijo reloj = new(new DateTimeOffset(2026, 12, 4, 10, 0, 0, TimeSpan.Zero));

        ServicioInspeccion servicio = new(repositorio, notificador, reloj);
        InformeInspeccion informe = servicio.Inspeccionar("9999ZZZ", ["Tacógrafo"], "flota@example.com");

        // "Verify" a mano: comprobar qué se llamó y con qué.
        Console.WriteLine($"Guardado: {repositorio.Guardados.Count} vez, aprobado = {repositorio.Guardados[0].Aprobado}");
        Console.WriteLine($"Emails: {notificador.Enviados.Count} → {notificador.Enviados[0].Destinatario}");
        Console.WriteLine($"Plazo exacto (reloj fijo): {informe.FechaLimiteReparacion:dd/MM/yyyy}");

        // Con Moq, todo esto (3 clases) se sustituye por:
        //   var repo = new Mock<IRepositorioVehiculos>();
        //   repo.Setup(r => r.Buscar(It.IsAny<string>())).Returns(camion);
        //   ...
        //   repo.Verify(r => r.GuardarInspeccion("9999ZZZ", false, It.IsAny<DateTimeOffset>()), Times.Once);
        // Moq escribe esas clases por ti, en ejecución, con Castle DynamicProxy (Reflection.Emit).
    }
}

// Dependencia "real" de la App: escribe en la consola en lugar de mandar un email.
internal sealed class NotificadorConsola : INotificador
{
    public void Enviar(string destinatario, string mensaje) =>
        Console.WriteLine($"  📧 a {destinatario}: {mensaje}");
}

// --- Dobles de prueba escritos a mano (lo que hace Moq por dentro) ---

internal sealed class RepositorioQueRecuerda : IRepositorioVehiculos
{
    public VehiculoMotorizado? Devolver { get; init; }                                          // ≈ Setup(...).Returns(...)
    public List<(string Matricula, bool Aprobado, DateTimeOffset Fecha)> Guardados { get; } = new();   // ≈ Verify

    public VehiculoMotorizado? Buscar(string matricula) => Devolver;

    public void GuardarInspeccion(string matricula, bool aprobado, DateTimeOffset fecha) =>
        Guardados.Add((matricula, aprobado, fecha));
}

internal sealed class NotificadorQueRecuerda : INotificador
{
    public List<(string Destinatario, string Mensaje)> Enviados { get; } = new();

    public void Enviar(string destinatario, string mensaje) => Enviados.Add((destinatario, mensaje));
}

// TimeProvider es una clase abstracta con métodos virtuales: basta con sobrescribir GetUtcNow.
internal sealed class RelojFijo : TimeProvider
{
    private readonly DateTimeOffset _ahora;

    public RelojFijo(DateTimeOffset ahora) => _ahora = ahora;

    public override DateTimeOffset GetUtcNow() => _ahora;
}
