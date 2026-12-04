using AutoShop.Store;
using BenchmarkDotNet.Attributes;

namespace AutoShop.Benchmarks;

// Avanzado 05 · Regex frente a spans para normalizar una matrícula.
// [MemoryDiagnoser] añade las columnas de memoria: bytes reservados por operación y recolecciones.
[MemoryDiagnoser]
public class MatriculaBenchmarks
{
    // [Params]: el benchmark se repite con cada valor. Uno válido y uno inválido (el caso rápido de rechazo).
    [Params("1234-bcd", "12A4 BCD")]
    public string Texto { get; set; } = string.Empty;

    [Benchmark(Baseline = true)]
    public string? ConRegex() => Patrones.NormalizarMatriculaConRegex(Texto);

    [Benchmark]
    public string? ConSpans() => Patrones.NormalizarMatricula(Texto);
}
