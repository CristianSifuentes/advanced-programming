```

BenchmarkDotNet v0.15.8, macOS 27.2.1 (26B131) [Darwin 27.2.0]
Apple M2, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

Job=ShortRun  Toolchain=InProcessEmitToolchain  IterationCount=3  
LaunchCount=1  WarmupCount=3  

```
| Method                  | Mean     | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------------ |---------:|---------:|---------:|------:|-------:|----------:|------------:|
| GetInvocationList       | 79.65 ns | 2.364 ns | 0.130 ns |  1.00 | 0.0267 |     224 B |        1.00 |
| EnumerateInvocationList | 58.00 ns | 4.475 ns | 0.245 ns |  0.73 | 0.0114 |      96 B |        0.43 |
