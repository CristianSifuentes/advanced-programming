using AutoShop.Store.Textos;

namespace AutoShop.Store.Campanas;

// ============================================================================
// Avanzado 13 · Campañas de revisión (llamadas a revisión del fabricante).
//
// Los fabricantes publican campañas: "los Seat León de tal serie deben cambiar la bomba de agua". El taller las
// consulta a un servicio EXTERNO por HTTP. Igual que con la base de datos (lección 6), el dominio no sabe nada de
// HTTP: define lo que necesita (ICatalogoCampanas) y AutoShop.Externos lo implementa con HttpClient.
// ============================================================================
public sealed record CampanaRevision(string Codigo, string Marca, string Modelo, string Descripcion, DateOnly Desde);

public interface ICatalogoCampanas
{
    // Las campañas abiertas para ese modelo. Lista vacía si no hay ninguna (nunca null).
    //
    // Avanzado 22 · ValueTask, no Task: la implementación con caché (CatalogoCampanasEnCache) responde casi siempre
    // SIN esperar a nada, y un Task<T> para un resultado que ya se tiene es un objeto nuevo en el heap en cada
    // llamada. ValueTask<T> es un struct que lleva el resultado dentro cuando ya está, y un Task solo cuando no.
    // Quien llama no cambia: 'await catalogo.BuscarAsync(...)'. Lo que no puede hacer es guardarlo y esperarlo dos
    // veces (ver la lección 22).
    ValueTask<IReadOnlyList<CampanaRevision>> BuscarAsync(string marca, string modelo, CancellationToken cancelacion = default);
}

// El caso de uso: avisar al propietario si su vehículo tiene campañas pendientes.
public sealed class ServicioCampanas(ICatalogoCampanas catalogo, INotificador notificador)
{
    private readonly ICatalogoCampanas _catalogo = catalogo ?? throw new ArgumentNullException(nameof(catalogo));
    private readonly INotificador _notificador = notificador ?? throw new ArgumentNullException(nameof(notificador));

    // Devuelve las campañas encontradas. Solo avisa si hay alguna y se conoce el email del propietario.
    public async Task<IReadOnlyList<CampanaRevision>> RevisarAsync(VehiculoMotorizado vehiculo, CancellationToken cancelacion = default)
    {
        ArgumentNullException.ThrowIfNull(vehiculo);
        IReadOnlyList<CampanaRevision> campanas = await _catalogo.BuscarAsync(vehiculo.Marca, vehiculo.Modelo, cancelacion);

        if (campanas.Count > 0 && vehiculo.Propietario?.Email is { } email)
        {
            await _notificador.EnviarAsync(
                email,
                TextosTaller.Formatear(nameof(Mensajes.CampanasPendientes), vehiculo.Propietario.Idioma,
                    vehiculo.Marca, vehiculo.Modelo, campanas.Count, string.Join("; ", campanas.Select(c => $"{c.Codigo} {c.Descripcion}"))),
                cancelacion);
        }

        return campanas;
    }
}
