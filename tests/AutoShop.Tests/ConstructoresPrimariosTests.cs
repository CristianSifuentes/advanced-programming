using System.Reflection;
using AutoShop.Store;

namespace AutoShop.Tests;

// Lección 35: constructores primarios con validación en los inicializadores.
public class ConstructoresPrimariosTests
{
    [Fact]
    public void OrdenTrabajo_SinVehiculo_Lanza()
    {
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => new OrdenTrabajo(null!));
        Assert.Equal("vehiculo", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ColaTaller_SinPlazas_Lanza(int plazas) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ColaTaller(plazas));

    [Theory]
    [InlineData("repositorio")]
    [InlineData("notificador")]
    [InlineData("reloj")]
    public void ServicioInspeccion_CadaDependenciaNull_LanzaConSuNombre(string cual)
    {
        IRepositorioVehiculos? repositorio = cual == "repositorio" ? null : new RepositorioVehiculosEnMemoria();
        INotificador? notificador = cual == "notificador" ? null : Moq.Mock.Of<INotificador>();
        TimeProvider? reloj = cual == "reloj" ? null : TimeProvider.System;

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => new ServicioInspeccion(repositorio!, notificador!, reloj!));

        Assert.Equal(cual, ex.ParamName);
    }

    // Que las dependencias sigan siendo readonly es una decisión de diseño: se comprueba.
    // Avanzado 02 · Un evento "field-like" (InspeccionCompletada) tiene un campo oculto con su mismo nombre que
    // NO puede ser readonly (+= lo reasigna). Ese campo es del evento, no una dependencia: se excluye.
    [Fact]
    public void ServicioInspeccion_SoloTieneCamposReadonly()
    {
        HashSet<string> eventos = [.. typeof(ServicioInspeccion).GetEvents().Select(e => e.Name)];

        Assert.All(
            typeof(ServicioInspeccion).GetFields(BindingFlags.Instance | BindingFlags.NonPublic).Where(c => !eventos.Contains(c.Name)),
            campo => Assert.True(campo.IsInitOnly, $"{campo.Name} debería ser readonly"));
    }
}
