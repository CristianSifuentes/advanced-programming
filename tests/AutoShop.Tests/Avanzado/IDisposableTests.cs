using System.Text;
using AutoShop.Store.Recursos;
using AutoShop.Tests.Dobles;

namespace AutoShop.Tests.Avanzado;

// Avanzado 11 · IDisposable: liberar SIEMPRE, una sola vez, y no dejar usar lo liberado.
public class IDisposableTests
{
    private static readonly DateTimeOffset Hoy = new(2026, 5, 4, 8, 30, 0, TimeSpan.Zero);

    // --- Elevadores: el recurso prestado ---

    [Fact]
    public async Task Reservar_OcupaUnElevadorYDisposeLoDevuelve()
    {
        using ElevadoresTaller elevadores = new(2);

        using (ReservaElevador reserva = await elevadores.ReservarAsync())
        {
            Assert.Equal(1, elevadores.Libres);
            Assert.True(reserva.Activa);
        }

        Assert.Equal(2, elevadores.Libres);
    }

    [Fact]
    public async Task Using_DevuelveElElevadorAunqueHayaUnaExcepcion()
    {
        using ElevadoresTaller elevadores = new(1);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            using ReservaElevador reserva = await elevadores.ReservarAsync();
            throw new InvalidOperationException("La reparación falla a mitad");
        });

        Assert.Equal(1, elevadores.Libres);
    }

    [Fact]
    public async Task DisposeDosVeces_DevuelveUnSoloElevador()
    {
        using ElevadoresTaller elevadores = new(2);
        ReservaElevador reserva = await elevadores.ReservarAsync();

        reserva.Dispose();
        reserva.Dispose();

        Assert.Equal(2, elevadores.Libres);   // si devolviera dos veces, SemaphoreSlim lanzaría SemaphoreFullException
        Assert.False(reserva.Activa);
    }

    [Fact]
    public async Task DisposeDesdeVariosHilosALaVez_DevuelveUnSoloElevador()
    {
        using ElevadoresTaller elevadores = new(3);
        ReservaElevador reserva = await elevadores.ReservarAsync();
        ReservaElevador otra = await elevadores.ReservarAsync();

        Parallel.For(0, 100, _ => reserva.Dispose());

        Assert.Equal(2, elevadores.Libres);
        otra.Dispose();
    }

    [Fact]
    public async Task TryReservar_ConTodosOcupados_DevuelveFalse()
    {
        using ElevadoresTaller elevadores = new(1);
        using ReservaElevador ocupado = await elevadores.ReservarAsync();

        Assert.False(elevadores.TryReservar(out ReservaElevador? reserva));
        Assert.Null(reserva);
    }

    [Fact]
    public async Task ReservarAsync_EsperaHastaQueSeDevuelvaUno()
    {
        using ElevadoresTaller elevadores = new(1);
        ReservaElevador primera = await elevadores.ReservarAsync();

        Task<ReservaElevador> esperando = elevadores.ReservarAsync();
        Assert.False(esperando.IsCompleted);

        primera.Dispose();
        using ReservaElevador segunda = await esperando.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(segunda.Activa);
    }

    [Fact]
    public async Task ElevadoresLiberados_NoSeUsanPeroLasReservasPendientesSePuedenDevolver()
    {
        ElevadoresTaller elevadores = new(1);
        ReservaElevador reserva = await elevadores.ReservarAsync();

        elevadores.Dispose();
        elevadores.Dispose();   // idempotente

        Assert.Throws<ObjectDisposedException>(() => elevadores.Libres);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => elevadores.ReservarAsync());
        reserva.Dispose();      // no lanza: devolver al taller cerrado no es un error de quien devuelve
    }

    // --- Diario: el recurso con búfer y el patrón completo ---

    [Fact]
    public void SinDispose_LasLineasSeQuedanEnElBufer()
    {
        using MemoryStream destino = new();
        DiarioTaller diario = new(destino, dejarAbierto: true, new RelojFalso(Hoy));

        diario.Anotar("Entra el Seat León");
        Assert.Equal(0, destino.Length);   // todavía en el búfer del StreamWriter

        diario.Dispose();
        Assert.Equal("2026-05-04 08:30:00 · Entra el Seat León" + Environment.NewLine, Texto(destino));
    }

    [Fact]
    public void Propiedad_DejarAbiertoDecideQuienCierraElStream()
    {
        MemoryStream prestado = new();
        MemoryStream propio = new();

        new DiarioTaller(prestado, dejarAbierto: true).Dispose();
        new DiarioTaller(propio, dejarAbierto: false).Dispose();

        Assert.True(prestado.CanWrite);   // sigue siendo de quien lo prestó
        Assert.False(propio.CanWrite);    // el diario era su dueño y lo cerró
        prestado.Dispose();
    }

    [Fact]
    public void UsarDespuesDeDispose_LanzaObjectDisposedException()
    {
        DiarioTaller diario = new(new MemoryStream());
        diario.Dispose();
        diario.Dispose();   // idempotente

        Assert.True(diario.Liberado);
        Assert.Throws<ObjectDisposedException>(() => diario.Anotar("tarde"));
    }

    [Fact]
    public void DiarioJornada_EscribeElCierreAntesDeQueLaBaseCierre()
    {
        using MemoryStream destino = new();
        using (DiarioJornada jornada = new(destino, dejarAbierto: true, new RelojFalso(Hoy)))
        {
            jornada.Anotar("Entra el Seat León");
            jornada.Anotar("Sale el Seat León");
        }

        string[] lineas = Texto(destino).Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, lineas.Length);
        Assert.EndsWith("Fin de jornada: 2 anotaciones", lineas[^1]);
    }

    [Fact]
    public async Task DiarioJornada_AwaitUsing_TambienEscribeElCierreUnaSolaVez()
    {
        using MemoryStream destino = new();
        DiarioJornada jornada = new(destino, dejarAbierto: true, new RelojFalso(Hoy));
        await using (jornada)
        {
            await jornada.AnotarAsync("Entra el Seat León");
        }
        jornada.Dispose();   // después de DisposeAsync: no repite el cierre

        string texto = Texto(destino);
        Assert.Single(texto.Split("Fin de jornada").Skip(1));
        Assert.EndsWith("Fin de jornada: 1 anotaciones" + Environment.NewLine, texto);
    }

    [Fact]
    public void AbrirFichero_AlLiberarSueltaElFichero()
    {
        string ruta = Path.Combine(Path.GetTempPath(), $"diario-{Guid.NewGuid():N}.log");
        try
        {
            using (DiarioTaller diario = DiarioTaller.AbrirFichero(ruta, new RelojFalso(Hoy)))
            {
                diario.Anotar("Abre el taller");
                // Mientras está abierto, nadie puede abrirlo en exclusiva.
                Assert.Throws<IOException>(() => new FileStream(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.None).Dispose());
            }

            using FileStream exclusivo = new(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.None);   // ya no lanza
            Assert.True(exclusivo.Length > 0);
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    private static string Texto(MemoryStream destino) => Encoding.UTF8.GetString(destino.ToArray());
}
