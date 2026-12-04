using AutoShop.Store;
using AutoShop.Tests.Dobles;

namespace AutoShop.Tests;

// Lección 32: ?.= en ServicioInspeccion.
public class AsignacionCondicionalNulaTests
{
    private static readonly DateTimeOffset Inicio = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    private static ServicioInspeccion Servicio(Coche coche) =>
        new(new RepositorioStub(coche), new NotificadorEspia(), new RelojFalso(Inicio));

    [Fact]
    public void ConPropietarioSinEmail_GuardaElEmailYCuentaElAviso()
    {
        Cliente dueno = new("12345678Z", "Lucía");
        Coche coche = new() { Propietario = dueno };

        Servicio(coche).Inspeccionar("1234 BCD", ["Frenos"], "lucia@example.com");

        Assert.Equal("lucia@example.com", dueno.Email);
        Assert.Equal(1, dueno.AvisosRecibidos);
    }

    [Fact]
    public void ConPropietarioConEmail_NoLoSobrescribe()
    {
        Cliente dueno = new("12345678Z", "Lucía", "lucia@example.com");
        Coche coche = new() { Propietario = dueno };

        Servicio(coche).Inspeccionar("1234 BCD", [], "otro@example.com");

        Assert.Equal("lucia@example.com", dueno.Email);
        Assert.Equal(0, dueno.AvisosRecibidos);   // aprobada: no hay aviso
    }

    [Fact]
    public void SinPropietario_NoLanza()
    {
        Coche coche = new();

        InformeInspeccion informe = Servicio(coche).Inspeccionar("1234 BCD", ["Luces"], "x@example.com");

        Assert.False(informe.Aprobado);
        Assert.Null(coche.Propietario);
    }
}
