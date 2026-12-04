using AutoShop.Store;
using AutoShop.Store.Eventos;
using Moq;

namespace AutoShop.Tests.Avanzado;

// Avanzado 02 · Eventos de ColaTaller y ServicioInspeccion, y sus suscriptores.
public class EventosTests
{
    private static Coche NuevoCoche(string modelo) => new("Seat", modelo, 200m, 4, 110m, "Gasolina", "Delantera");

    [Fact]
    public void Llegar_LanzaVehiculoLlegado_ConLaPosicionYElSender()
    {
        ColaTaller cola = new(3);
        List<(object? Sender, int Posicion)> recibidos = [];
        cola.VehiculoLlegado += (sender, e) => recibidos.Add((sender, e.Posicion));

        cola.Llegar(NuevoCoche("Ibiza"));
        cola.Llegar(NuevoCoche("León"));

        Assert.Equal([(cola, 1), (cola, 2)], recibidos);
    }

    [Fact]
    public void Llegar_SinSuscriptores_NoFalla()
    {
        ColaTaller cola = new(1);

        Assert.True(cola.Llegar(NuevoCoche("Ibiza")).Exito);
    }

    [Fact]
    public void TryAtenderSiguiente_LanzaVehiculoAtendido()
    {
        ColaTaller cola = new(2);
        Coche coche = NuevoCoche("Ibiza");
        VehiculoMotorizado? atendido = null;
        cola.VehiculoAtendido += (_, e) => atendido = e.Vehiculo;
        cola.Llegar(coche);

        cola.TryAtenderSiguiente(out _);

        Assert.Same(coche, atendido);
    }

    [Fact]
    public void ColaLlena_IgnoraElMismoManejadorSuscritoDosVeces()
    {
        ColaTaller cola = new(1);
        int avisos = 0;
        EventHandler<ColaLlenaEventArgs> manejador = (_, _) => avisos++;
        cola.ColaLlena += manejador;
        cola.ColaLlena += manejador;
        cola.Llegar(NuevoCoche("Ibiza"));

        cola.Llegar(NuevoCoche("León"));

        Assert.Equal(1, avisos);
    }

    [Fact]
    public void ColaLlena_TrasDesuscribirse_NoAvisa()
    {
        ColaTaller cola = new(1);
        int avisos = 0;
        EventHandler<ColaLlenaEventArgs> manejador = (_, _) => avisos++;
        cola.ColaLlena += manejador;
        cola.ColaLlena -= manejador;
        cola.Llegar(NuevoCoche("Ibiza"));

        cola.Llegar(NuevoCoche("León"));

        Assert.Equal(0, avisos);
    }

    [Fact]
    public void ExcepcionEnUnManejador_CortaLosSiguientes_PeroElEstadoYaCambio()
    {
        ColaTaller cola = new(2);
        bool segundoEjecutado = false;
        cola.VehiculoLlegado += (_, _) => throw new InvalidOperationException();
        cola.VehiculoLlegado += (_, _) => segundoEjecutado = true;

        Assert.Throws<InvalidOperationException>(() => cola.Llegar(NuevoCoche("Ibiza")));
        Assert.False(segundoEjecutado);
        Assert.Equal(1, cola.EnEspera);
    }

    [Fact]
    public void PanelTurnos_MuestraLlegadasYAtenciones_YDejaDeEscucharTrasDispose()
    {
        ColaTaller cola = new(3);
        PanelTurnos panel = new(cola);
        cola.Llegar(NuevoCoche("Ibiza"));
        cola.TryAtenderSiguiente(out _);

        panel.Dispose();
        cola.Llegar(NuevoCoche("León"));

        Assert.Equal(["Turno 1: Seat Ibiza", "Pase a boxes: Seat Ibiza"], panel.Pantalla);
    }

    [Fact]
    public async Task InspeccionCompletada_LlegaAEstadisticas()
    {
        Mock<IRepositorioVehiculos> repositorio = new();
        repositorio.Setup(r => r.BuscarAsync("1234 BCD", It.IsAny<CancellationToken>())).ReturnsAsync(NuevoCoche("León"));
        ServicioInspeccion servicio = new(repositorio.Object, Mock.Of<INotificador>(), TimeProvider.System);
        EstadisticasInspeccion estadisticas = new();
        estadisticas.Escuchar(servicio);

        await servicio.InspeccionarAsync("1234 BCD", [], "a@example.com");
        await servicio.InspeccionarAsync("1234 BCD", ["Luces"], "a@example.com");
        estadisticas.DejarDeEscuchar(servicio);
        await servicio.InspeccionarAsync("1234 BCD", [], "a@example.com");

        Assert.Equal(1, estadisticas.Favorables);
        Assert.Equal(1, estadisticas.Desfavorables);
    }
}
