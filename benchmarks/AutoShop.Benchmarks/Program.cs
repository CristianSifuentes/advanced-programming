using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.Emit;

// Avanzado 05 · Punto de entrada de BenchmarkDotNet. BenchmarkSwitcher deja elegir qué medir con --filter.
// Ver el README (sección 5) para los comandos y los resultados obtenidos en este proyecto.
//
// Por defecto BenchmarkDotNet genera y compila un proyecto aparte para cada benchmark, y para eso necesita
// reconocer el runtime. La versión 0.15.8 aún no conoce net11.0 (NotImplementedException: NotRecognized), así
// que se usa el toolchain "en proceso": mide dentro de este mismo proceso, ya compilado en Release.
// Es un poco menos aislado (comparte proceso y JIT), suficiente para comparar dos versiones de un método.
IConfig config = DefaultConfig.Instance
    .AddJob(Job.ShortRun.WithToolchain(InProcessEmitToolchain.Instance))
    .WithOptions(ConfigOptions.DisableOptimizationsValidator);

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, config);
