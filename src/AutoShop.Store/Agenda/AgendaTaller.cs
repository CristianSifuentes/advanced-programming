namespace AutoShop.Store.Agenda;

// ============================================================================
// Avanzado 12 · yield: secuencias que se GENERAN a medida que se piden.
// https://www.netmentor.es/entrada/yield-programacion
//
// ¿Cuáles son los próximos huecos libres del taller? La respuesta es una secuencia INFINITA: siempre hay un día
// siguiente. Con una List habría que decidir de antemano cuántos calcular; con yield, quien pide decide:
//   agenda.HuecosLibres(ahora, TimeSpan.FromHours(1)).Take(3)     → calcula exactamente 3 y se detiene
//
// Piezas:
//   HuecosDelDia     iterador FINITO con 'yield break': un sábado o domingo no tiene huecos
//   HuecosLibres     iterador INFINITO (while (true)) que compone el anterior día a día
//   Validación       fuera del iterador (método normal + función local): si no, el error saldría al recorrer
//
// Matices respecto al artículo:
//   - Una secuencia infinita nunca debe acabar en ToList(), Count() ni OrderBy(): no terminan. Siempre Take,
//     TakeWhile o First antes. Por eso el nombre y el comentario lo dicen.
//   - Recorrer dos veces EJECUTA dos veces (no hay caché): si el cálculo es caro o cambia entre recorridos,
//     materializar con ToList() una vez (y con Take, claro).
// ============================================================================
public sealed class AgendaTaller
{
    private readonly HashSet<DateTime> _reservas = [];

    public TimeOnly Apertura { get; init; } = new(8, 0);

    public TimeOnly Cierre { get; init; } = new(18, 0);

    public int Reservas => _reservas.Count;

    public bool Reservar(DateTime hueco) => _reservas.Add(hueco);

    public bool EstaLibre(DateTime hueco) => !_reservas.Contains(hueco);

    // Huecos de un día, en orden. Finito: termina al llegar al cierre... o antes de empezar, con yield break.
    public IEnumerable<DateTime> HuecosDelDia(DateOnly dia, TimeSpan duracion)
    {
        ValidarDuracion(duracion);
        return Generar();

        IEnumerable<DateTime> Generar()
        {
            if (dia.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                yield break;   // termina la secuencia: vacía, no null
            }

            for (DateTime hueco = dia.ToDateTime(Apertura); hueco + duracion <= dia.ToDateTime(Cierre); hueco += duracion)
            {
                if (EstaLibre(hueco))
                {
                    yield return hueco;
                }
            }
        }
    }

    // INFINITA: no se puede recorrer entera. Huecos libres a partir de 'desde', día tras día.
    public IEnumerable<DateTime> HuecosLibres(DateTime desde, TimeSpan duracion)
    {
        ValidarDuracion(duracion);   // se ejecuta AL LLAMAR, no al recorrer
        return Generar();

        IEnumerable<DateTime> Generar()
        {
            for (DateOnly dia = DateOnly.FromDateTime(desde); ; dia = dia.AddDays(1))
            {
                foreach (DateTime hueco in HuecosDelDia(dia, duracion))
                {
                    if (hueco >= desde)
                    {
                        yield return hueco;
                    }
                }
            }
        }
    }

    private void ValidarDuracion(TimeSpan duracion)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duracion, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(duracion, Cierre - Apertura);   // si no, HuecosLibres no acabaría nunca de buscar
    }
}
