```

BenchmarkDotNet v0.15.8, macOS 27.2.1 (26B131) [Darwin 27.2.0]
Apple M2, 1 CPU, 8 logical and 8 physical cores
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

Job=ShortRun  Toolchain=InProcessEmitToolchain  IterationCount=3  
LaunchCount=1  WarmupCount=3  

```
| Method   | Texto    | Mean       | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------- |--------- |-----------:|----------:|----------:|------:|-------:|----------:|------------:|
| **ConRegex** | **1234-bcd** | **141.048 ns** | **5.2831 ns** | **0.2896 ns** |  **1.00** | **0.0763** |     **640 B** |        **1.00** |
| ConSpans | 1234-bcd |  12.625 ns | 0.4467 ns | 0.0245 ns |  0.09 | 0.0048 |      40 B |        0.06 |
|          |          |            |           |           |       |        |           |             |
| **ConRegex** | **12A4 BCD** |  **13.836 ns** | **2.9913 ns** | **0.1640 ns** |  **1.00** |      **-** |         **-** |          **NA** |
| ConSpans | 12A4 BCD |   3.324 ns | 0.0750 ns | 0.0041 ns |  0.24 |      - |         - |          NA |
