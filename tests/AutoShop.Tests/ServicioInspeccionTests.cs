using AutoShop.Store;
using Moq;

namespace AutoShop.Tests;

// Lección 18 · Mocks con Moq.
//
// ServicioInspeccion tiene tres dependencias. Un test UNITARIO prueba solo su lógica, así que
// las tres se sustituyen por objetos simulados que controlamos desde el test:
//
//   Mock<IRepositorioVehiculos> repo = new();
//   repo.Setup(r => r.BuscarAsync("1234ABC", It.IsAny<CancellationToken>())).ReturnsAsync(moto);   → "cuando te pidan esto, devuelve aquello"
//   servicio = new ServicioInspeccion(repo.Object, ...);  → .Object es el objeto falso, del tipo de la interfaz
//   repo.Verify(r => r.GuardarInspeccionAsync(..., It.IsAny<CancellationToken>()), Times.Once);   → "¿te llamaron así?"
//
// Por dentro, Moq genera EN EJECUCIÓN una clase que implementa la interfaz (o deriva de la clase)
// usando Castle DynamicProxy. Por eso solo puede simular interfaces y miembros virtual/abstract
// de clases NO selladas (ver MockDeClasesTests, y la lección 5 sobre sealed).
//
// Sobre Moq: en agosto de 2023 la versión 4.20.0 incluyó "SponsorLink", que leía el email de git
// del desarrollador. Hubo mucha polémica (el artículo lo menciona) y se retiró en 4.20.2.
// Aquí se usa 4.21.0. Alternativas populares: NSubstitute y FakeItEasy.
public class ServicioInspeccionTests
{
    private const string Matricula = "1234 BCD";   // ya normalizada (lección 20)
    private const string Email = "dueno@example.com";

    // Una hora FIJA para todo el test: el resultado no depende de cuándo se ejecute.
    private static readonly DateTimeOffset Ahora = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<IRepositorioVehiculos> _repositorio = new();
    private readonly Mock<INotificador> _notificador = new();
    private readonly Mock<TimeProvider> _reloj = new();   // TimeProvider es una CLASE abstracta: también se puede
    private readonly ServicioInspeccion _servicio;

    // xUnit crea una instancia NUEVA de esta clase para CADA test: el constructor hace de "setup"
    // común y ningún test ve los mocks de otro.
    public ServicioInspeccionTests()
    {
        _reloj.Setup(r => r.GetUtcNow()).Returns(Ahora);
        _servicio = new ServicioInspeccion(_repositorio.Object, _notificador.Object, _reloj.Object);
    }

    private static Moto NuevaMoto() => new("Ducati", "Monster", 250m, 2, 111m, "Gasolina", 937);

    [Fact]
    public async Task Inspeccionar_SinDefectos_GuardaFavorableYNoAvisa()
    {
        // Arrange: Setup + Returns
        _repositorio.Setup(r => r.BuscarAsync(Matricula, It.IsAny<CancellationToken>())).ReturnsAsync(NuevaMoto());

        // Act
        InformeInspeccion informe = await _servicio.InspeccionarAsync(Matricula, [], Email);

        // Assert sobre el RESULTADO...
        Assert.True(informe.Aprobado);
        Assert.Equal(Ahora, informe.Fecha);
        Assert.Null(informe.FechaLimiteReparacion);

        // ...y sobre las INTERACCIONES (Verify): esto es lo que un mock añade a un test normal.
        _repositorio.Verify(r => r.GuardarInspeccionAsync(Matricula, true, Ahora, It.IsAny<CancellationToken>()), Times.Once);
        _notificador.Verify(n => n.EnviarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Inspeccionar_ConDefectos_GuardaDesfavorableYAvisaConElPlazo()
    {
        _repositorio.Setup(r => r.BuscarAsync(Matricula, It.IsAny<CancellationToken>())).ReturnsAsync(NuevaMoto());

        InformeInspeccion informe = await _servicio.InspeccionarAsync(Matricula, ["Frenos", "Luz trasera"], Email);

        Assert.False(informe.Aprobado);
        Assert.Equal(Ahora.AddDays(30), informe.FechaLimiteReparacion);   // exacto gracias al reloj simulado

        _repositorio.Verify(r => r.GuardarInspeccionAsync(Matricula, false, Ahora, It.IsAny<CancellationToken>()), Times.Once);

        // It.Is<T>(condición): comprueba el argumento sin exigir el texto completo.
        _notificador.Verify(n => n.EnviarAsync(
            Email,
            It.Is<string>(m => m.Contains("Frenos", StringComparison.Ordinal) && m.Contains("03/01/2027", StringComparison.Ordinal)), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Inspeccionar_ConDefectos_ElMensajeLlevaElVehiculo()
    {
        _repositorio.Setup(r => r.BuscarAsync(Matricula, It.IsAny<CancellationToken>())).ReturnsAsync(NuevaMoto());

        // Callback: CAPTURAR lo que se le pasó al mock para comprobarlo con Assert normales.
        string? mensajeEnviado = null;
        _notificador
            .Setup(n => n.EnviarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, CancellationToken>((_, mensaje, _) => mensajeEnviado = mensaje);

        await _servicio.InspeccionarAsync(Matricula, ["Neumático"], Email);

        Assert.NotNull(mensajeEnviado);
        Assert.StartsWith("Ducati Monster (1234 BCD)", mensajeEnviado, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Inspeccionar_MatriculaDesconocida_LanzaYNoGuardaNada()
    {
        // Sin Setup, un mock "Loose" (el modo por defecto) devuelve el valor por defecto: null.
        // Es justo el caso "no encontrado", sin escribir nada.
        // Avanzado 07 · Para un método que devuelve Task<T>, Moq devuelve un Task YA COMPLETADO con default(T):
        // await recibe null, no una excepción.

        VehiculoNoEncontradoException ex = await Assert.ThrowsAsync<VehiculoNoEncontradoException>(
            () => _servicio.InspeccionarAsync("0000XXX", [], Email));

        Assert.Equal("0000 XXX", ex.Matricula);   // normalizada
        _repositorio.Verify(r => r.GuardarInspeccionAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
        _notificador.VerifyNoOtherCalls();   // ninguna llamada al notificador, de ningún tipo
    }

    [Fact]
    public async Task Inspeccionar_SiElRepositorioFalla_LaExcepcionLlegaAlLlamador()
    {
        _repositorio.Setup(r => r.BuscarAsync(Matricula, It.IsAny<CancellationToken>())).ReturnsAsync(NuevaMoto());
        // Setup + Throws: simular un fallo que en la vida real sería difícil de provocar (base de datos caída).
        _repositorio
            .Setup(r => r.GuardarInspeccionAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException("Base de datos sin respuesta"));

        await Assert.ThrowsAsync<TimeoutException>(() => _servicio.InspeccionarAsync(Matricula, ["Frenos"], Email));

        // Como falló al guardar, no se avisó al dueño de una inspección que no consta.
        _notificador.Verify(n => n.EnviarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("1234-bcd")]
    [InlineData("1234bcd")]
    public async Task Inspeccionar_MatriculaEnOtroFormato_SeNormalizaAntesDeBuscar(string entrada)
    {
        _repositorio.Setup(r => r.BuscarAsync(Matricula, It.IsAny<CancellationToken>())).ReturnsAsync(NuevaMoto());

        InformeInspeccion informe = await _servicio.InspeccionarAsync(entrada, [], Email);

        Assert.Equal(Matricula, informe.Matricula);
        _repositorio.Verify(r => r.BuscarAsync("1234 BCD", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("1234ABC")]    // A es vocal: las matrículas españolas no llevan vocales
    [InlineData("123BCD")]
    [InlineData("1234 BCD\n")]
    public async Task Inspeccionar_MatriculaInvalida_LanzaSinTocarElRepositorio(string entrada)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _servicio.InspeccionarAsync(entrada, [], Email));

        _repositorio.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MockStrict_FallaAnteCualquierLlamadaNoPreparada()
    {
        // MockBehavior.Strict: toda llamada sin Setup lanza MockException.
        // Útil para asegurarse de que el código NO hace nada que no esperamos.
        Mock<IRepositorioVehiculos> estricto = new(MockBehavior.Strict);
        ServicioInspeccion servicio = new(estricto.Object, _notificador.Object, _reloj.Object);

        await Assert.ThrowsAsync<MockException>(() => servicio.InspeccionarAsync(Matricula, [], Email));
    }
}

// Qué se puede y qué no se puede simular con Moq.
public class MockDeClasesTests
{
    [Fact]
    public void Moto_MiembroVirtual_SePuedeSimular()
    {
        // Moto NO es sealed (lección 5): Moq puede crear una derivada en ejecución.
        // Los argumentos se pasan al constructor de Moto.
        Mock<Moto> moto = new("Honda", "CB500", 180m, 2, 47m, "Gasolina", 471);
        moto.Setup(m => m.Tipo).Returns("Moto simulada");   // Tipo es override → virtual

        Assert.Equal("Moto simulada", moto.Object.Tipo);
    }

    [Fact]
    public void Moto_MiembroNoVirtual_NoSePuedeSimular()
    {
        Mock<Moto> moto = new("Honda", "CB500", 180m, 2, 47m, "Gasolina", 471);

        // Evaluar no es virtual: una clase derivada no puede sustituirlo.
        Assert.Throws<NotSupportedException>(() => moto.Setup(m => m.Evaluar(true)));
    }

    [Fact]
    public void Coche_EsSealed_NoSePuedeSimular()
    {
        // Falla ya al crear el Mock: Moq comprueba antes que el tipo se pueda derivar.
        NotSupportedException ex = Assert.Throws<NotSupportedException>(() => new Mock<Coche>());

        // "Type to mock (Coche) must be an interface, a delegate, or a non-sealed, non-static class."
        Assert.Contains("non-sealed", ex.Message, StringComparison.Ordinal);
        // Por eso, si una clase sellada es una dependencia, se extrae una interfaz y se depende de ella.
    }

    [Fact]
    public void Moto_ConRelojSimulado_GuardaLaFechaExacta()
    {
        // Arregla el ⚠️ del test de la lección 17: ahora la fecha se comprueba con Equal, no con InRange.
        DateTimeOffset fija = new(2026, 12, 4, 9, 30, 0, TimeSpan.Zero);
        Mock<TimeProvider> reloj = new();
        reloj.Setup(r => r.GetUtcNow()).Returns(fija);
        reloj.Setup(r => r.LocalTimeZone).Returns(TimeZoneInfo.Utc);
        Moto moto = new("Honda", "CB500", 180m, 2, 47m, "Gasolina", 471) { Reloj = reloj.Object };

        moto.Evaluar(true, "OK");

        Assert.Equal(fija.DateTime, moto.FechaEvaluacion);
        Assert.Equal(0, moto.DiasDesdeEvaluacion);

        // "Pasan" 40 días sin esperar: solo cambia lo que devuelve el mock.
        reloj.Setup(r => r.GetUtcNow()).Returns(fija.AddDays(40));
        Assert.Equal(40, moto.DiasDesdeEvaluacion);
    }
}
