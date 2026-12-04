using AutoShop.Store;
using AutoShop.Store.Inspeccion;
using AutoShop.Tests.Dobles;

namespace AutoShop.Tests.Avanzado;

// Avanzado 09 · Operadores del railway y la inspección con Resultado.
public class PatronResultTests
{
    [Fact]
    public void Map_SobreUnError_NoEjecutaLaFuncion()
    {
        bool ejecutada = false;

        Resultado<int> resultado = Resultado<int>.Error("falló").Map(x => { ejecutada = true; return x + 1; });

        Assert.False(ejecutada);
        Assert.Equal(["falló"], resultado.Errores);
    }

    [Fact]
    public void Bind_EncadenaYSeQuedaConElPrimerError()
    {
        Resultado<int> resultado = Resultado<int>.Ok(1)
            .Bind(_ => Resultado<int>.Error("primero"))
            .Bind(_ => Resultado<int>.Error("segundo"));

        Assert.Equal(["primero"], resultado.Errores);
    }

    [Fact]
    public void Ensure_ConvierteUnaCondicionFalsaEnError()
    {
        Assert.True(Resultado<int>.Ok(3).Ensure(x => x > 2, _ => "pequeño").Exito);
        Assert.Equal(["2 es pequeño"], Resultado<int>.Ok(2).Ensure(x => x > 2, x => $"{x} es pequeño").Errores);
    }

    [Fact]
    public void Tap_SoloSeEjecutaEnElRailDeExito()
    {
        int vistas = 0;

        Resultado<int>.Ok(1).Tap(_ => vistas++);
        Resultado<int>.Error("x").Tap(_ => vistas++);

        Assert.Equal(1, vistas);
    }

    [Fact]
    public void Match_DevuelveUnValorDeCadaRail()
    {
        Assert.Equal("ok 1", Resultado<int>.Ok(1).Match(v => $"ok {v}", e => e[0]));
        Assert.Equal("mal", Resultado<int>.Error("mal").Match(v => $"ok {v}", e => e[0]));
    }

    [Fact]
    public void AResultado_ConvierteNullEnError()
    {
        string? nada = null;

        Assert.False(nada.AResultado("no está").Exito);
        Assert.Equal("hola", "hola".AResultado("no está").Valor);
    }

    [Fact]
    public async Task BindAsync_YMapAsync_EncadenanTareas()
    {
        Resultado<string> resultado = await Resultado<int>.Ok(20)
            .BindAsync(x => Task.FromResult(Resultado<int>.Ok(x + 1)))
            .MapAsync(x => Task.FromResult($"#{x}"));

        Assert.Equal("#21", resultado.Valor);
    }

    private static (ServicioInspeccion Servicio, NotificadorEspia Espia) Montar(VehiculoMotorizado vehiculo)
    {
        NotificadorEspia espia = new();
        return (new ServicioInspeccion(new RepositorioStub(vehiculo), espia, new RelojFalso(DateTimeOffset.UnixEpoch)), espia);
    }

    [Fact]
    public async Task IntentarInspeccionar_ConTodoBien_DevuelveElInforme()
    {
        (ServicioInspeccion servicio, _) = Montar(new Coche());

        Resultado<InformeInspeccion> resultado = await servicio.IntentarInspeccionarAsync("1234-bcd", new Inspector(), "a@example.com");

        Assert.True(resultado.Exito);
        Assert.Equal("1234 BCD", resultado.Valor!.Matricula);
    }

    [Fact]
    public async Task IntentarInspeccionar_MatriculaInvalida_EsUnErrorYNoUnaExcepcion()
    {
        (ServicioInspeccion servicio, _) = Montar(new Coche());

        Resultado<InformeInspeccion> resultado = await servicio.IntentarInspeccionarAsync("12A4", new Inspector(), "a@example.com");

        Assert.Contains("no es una matrícula válida", Assert.Single(resultado.Errores), StringComparison.Ordinal);
    }

    [Fact]
    public async Task IntentarInspeccionar_VehiculoDesconocido_EsUnError()
    {
        NotificadorEspia espia = new();
        ServicioInspeccion servicio = new(new RepositorioStub(null), espia, TimeProvider.System);

        Resultado<InformeInspeccion> resultado = await servicio.IntentarInspeccionarAsync("1234 BCD", new Inspector(), "a@example.com");

        Assert.Contains("No hay ningún vehículo", Assert.Single(resultado.Errores), StringComparison.Ordinal);
    }

    [Fact]
    public async Task IntentarInspeccionar_ConElMotorEncendido_NoRegistraNiAvisa()
    {
        Coche coche = new();
        coche.Arrancar();
        (ServicioInspeccion servicio, NotificadorEspia espia) = Montar(coche);
        bool completada = false;
        servicio.InspeccionCompletada += (_, _) => completada = true;

        Resultado<InformeInspeccion> resultado = await servicio.IntentarInspeccionarAsync("1234 BCD", new Inspector(ReglasInspeccion.Basicas), "a@example.com");

        Assert.False(resultado.Exito);
        Assert.False(completada);
        Assert.Empty(espia.Enviados);
    }
}
