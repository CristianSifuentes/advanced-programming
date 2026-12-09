using AutoShop.Store.Campanas;
using BenchmarkDotNet.Attributes;

namespace AutoShop.Benchmarks;

// Avanzado 22 · Un acierto de caché devuelto como Task<T> frente a ValueTask<T>.
//   SoloTaskFromResult  el coste de crear un Task<T> completado, sin caché alrededor
//   SoloTaskGuardado    devolver siempre el MISMO Task<T> completado (la alternativa a ValueTask cuando se puede)
//   CacheConTask        la misma búsqueda en caché, pero con la interfaz en Task<T>: Task.FromResult en cada acierto
//   CacheConValueTask   CatalogoCampanasEnCache tal cual: el resultado va dentro del struct
[MemoryDiagnoser]
public class CacheCampanasBenchmarks
{
    private static readonly IReadOnlyList<CampanaRevision> Campanas = [new("R-1", "Seat", "León", "Bomba de agua", new DateOnly(2026, 1, 1))];
    private readonly Task<IReadOnlyList<CampanaRevision>> _guardado = Task.FromResult(Campanas);
    private CatalogoCampanasEnCache _cache = null!;

    [GlobalSetup]
    public void Preparar()
    {
        _cache = new CatalogoCampanasEnCache(() => new CatalogoFijo(), TimeProvider.System, TimeSpan.FromHours(1));
        _cache.BuscarAsync("Seat", "León").AsTask().GetAwaiter().GetResult();   // la primera llena la caché
    }

    [Benchmark]
    public async Task<int> SoloTaskFromResult() => (await Task.FromResult(Campanas)).Count;

    [Benchmark]
    public async Task<int> SoloTaskGuardado() => (await _guardado).Count;

    [Benchmark(Baseline = true)]
    public async Task<int> CacheConTask() => (await BuscarComoTask()).Count;

    [Benchmark]
    public async ValueTask<int> CacheConValueTask() => (await _cache.BuscarAsync("Seat", "León")).Count;

    // Lo que tendría que hacer la caché si la interfaz devolviera Task<T>: el acierto ya está, pero hay que meterlo
    // en un Task nuevo.
    private Task<IReadOnlyList<CampanaRevision>> BuscarComoTask()
    {
        ValueTask<IReadOnlyList<CampanaRevision>> acierto = _cache.BuscarAsync("Seat", "León");
        return acierto.IsCompletedSuccessfully ? Task.FromResult(acierto.Result) : acierto.AsTask();
    }

    private sealed class CatalogoFijo : ICatalogoCampanas
    {
        public ValueTask<IReadOnlyList<CampanaRevision>> BuscarAsync(string marca, string modelo, CancellationToken cancelacion = default) => new(Campanas);
    }
}
