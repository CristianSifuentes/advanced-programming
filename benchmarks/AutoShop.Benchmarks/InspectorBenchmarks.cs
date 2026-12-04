using AutoShop.Store;
using AutoShop.Store.Inspeccion;
using BenchmarkDotNet.Attributes;

namespace AutoShop.Benchmarks;

// Avanzado 05 · Recorrer un delegado multicast: GetInvocationList() + Cast frente a EnumerateInvocationList.
[MemoryDiagnoser]
public class InspectorBenchmarks
{
    private readonly ReglaInspeccion _reglas;
    private readonly Inspector _inspector;
    private readonly Coche _coche = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera");

    public InspectorBenchmarks()
    {
        _inspector = new Inspector(ReglasInspeccion.Basicas);
        _reglas = (ReglaInspeccion)Delegate.Combine([.. ReglasInspeccion.Basicas])!;
    }

    [Benchmark(Baseline = true)]
    public IReadOnlyList<string> GetInvocationList() => InspectorOriginal.Revisar(_reglas, _coche);

    [Benchmark]
    public IReadOnlyList<string> EnumerateInvocationList() => _inspector.Revisar(_coche);
}
