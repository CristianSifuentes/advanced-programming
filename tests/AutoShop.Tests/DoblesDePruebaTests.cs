using AutoShop.Store;
using AutoShop.Tests.Dobles;
using Moq;

namespace AutoShop.Tests;

// Lección 30 · El MISMO comportamiento probado con distintos dobles.
// Comportamiento: "una inspección con defectos avisa al dueño con un plazo de 30 días".
public class DoblesDePruebaTests
{
    private static readonly DateTimeOffset Inicio = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
    private const string Email = "dueno@example.com";

    private static Coche NuevoCoche() => new("Seat", "León", 220m, 4, 150m, "Diésel", "Delantera");

    // Dummy: el notificador es obligatorio en el constructor, pero sin defectos no debe usarse.
    [Fact]
    public async Task ConDummy_SinDefectosNoSeNotifica()
    {
        ServicioInspeccion servicio = new(new RepositorioStub(NuevoCoche()), new NotificadorDummy(), new RelojFalso(Inicio));

        InformeInspeccion informe = await servicio.InspeccionarAsync("1234 BCD", [], Email);

        Assert.True(informe.Aprobado);   // si hubiera notificado, el dummy habría lanzado
    }

    // Stub + Spy: verificación de ESTADO. Se mira lo que quedó apuntado, con Assert normales.
    [Fact]
    public async Task ConStubYEspia_AvisaConElPlazo()
    {
        NotificadorEspia espia = new();
        ServicioInspeccion servicio = new(new RepositorioStub(NuevoCoche()), espia, new RelojFalso(Inicio));

        await servicio.InspeccionarAsync("1234 BCD", ["Frenos"], Email);

        (string destinatario, string mensaje) = Assert.Single(espia.Enviados);
        Assert.Equal(Email, destinatario);
        Assert.Contains("03/01/2027", mensaje, StringComparison.Ordinal);
    }

    // Mock: verificación de COMPORTAMIENTO. Se comprueba la LLAMADA, no un estado.
    // Ventaja: no hay que escribir ninguna clase (Moq la genera). Inconveniente: el test conoce las
    // llamadas internas. Si el servicio pasara a enviar dos avisos más cortos en vez de uno,
    // Times.Once fallaría aunque el dueño quedara igual de bien avisado ("sobreespecificar").
    [Fact]
    public async Task ConMock_AvisaConElPlazo()
    {
        Mock<IRepositorioVehiculos> repositorio = new();
        repositorio.Setup(r => r.BuscarAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(NuevoCoche());   // esta parte es un STUB
        Mock<INotificador> notificador = new();
        ServicioInspeccion servicio = new(repositorio.Object, notificador.Object, new RelojFalso(Inicio));

        await servicio.InspeccionarAsync("1234 BCD", ["Frenos"], Email);

        // Y esta es la que lo convierte en MOCK: la expectativa sobre la interacción.
        notificador.Verify(n => n.EnviarAsync(Email, It.Is<string>(m => m.Contains("03/01/2027", StringComparison.Ordinal)), It.IsAny<CancellationToken>()), Times.Once);
    }

    // Fake: el repositorio en memoria FUNCIONA (guarda y encuentra). Detecta lo que un stub no puede:
    // el stub devuelve el coche para CUALQUIER matrícula, así que no prueba que "1234-bcd" se normalice.
    [Fact]
    public async Task ConFake_LaMatriculaSeNormalizaDeVerdad()
    {
        RepositorioVehiculosEnMemoria repositorio = new();
        repositorio.Registrar("1234 BCD", NuevoCoche());
        RelojFalso reloj = new(Inicio);
        ServicioInspeccion servicio = new(repositorio, new NotificadorEspia(), reloj);

        await servicio.InspeccionarAsync("1234-bcd", ["Frenos"], Email);
        reloj.Avanzar(TimeSpan.FromDays(20));
        await servicio.InspeccionarAsync("1234bcd", [], Email);

        Assert.Equal(["2026-12-04 1234 BCD: desfavorable", "2026-12-24 1234 BCD: favorable"], repositorio.Historial);
        await Assert.ThrowsAsync<VehiculoNoEncontradoException>(() => servicio.InspeccionarAsync("9999 ZZZ", [], Email));
    }

    // Fake de reloj con una clase del dominio: avanzar el tiempo sin esperar.
    [Fact]
    public void ConRelojFalso_LosDiasDesdeLaEvaluacionSonExactos()
    {
        RelojFalso reloj = new(Inicio);
        Moto moto = new("Honda", "CB650R", 210m, 2, 95m, "Gasolina", 649) { Reloj = reloj };

        moto.Evaluar(aprobado: true);
        reloj.Avanzar(TimeSpan.FromDays(45));

        Assert.Equal(45, moto.DiasDesdeEvaluacion);
    }
}
