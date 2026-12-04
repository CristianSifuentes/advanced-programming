# Advanced Programming (C# / .NET)

Módulo de programación avanzada con C# 15 / .NET 11, siguiendo las 24 lecciones del curso [Programación avanzada de NetMentor](https://www.netmentor.es/curso/programacion-avanzada): delegados, eventos, lambdas, varianza, rendimiento, base de datos, asincronía, inmutabilidad, el patrón Result, tests de integración con Docker, `IDisposable`, `yield`, `HttpClient`, localización, SignalR, comparación de objetos, logs, Native AOT, *thread pool starvation*, `var`, `ValueTask`, `Channels` y el impacto real de la asincronía en la CPU.

No empieza de cero: parte del proyecto **AutoShop** del curso intermedio (la jerarquía `Vehiculo` → `VehiculoMotorizado` → `Coche` / `Moto` / `Camion`, el taller con `ColaTaller`, `OrdenTrabajo`, `ServicioInspeccion`, `Almacen`…) y cada lección lo hace evolucionar. El código de las lecciones anteriores no se tira: se mejora, y los comentarios dicen qué había antes y por qué cambió.

## Cómo ejecutarlo

```bash
dotnet build
dotnet test
dotnet run --project src/AutoShop.App
```

- `dotnet run` ejecuta las lecciones del curso avanzado en orden. Para una sola: `dotnet run --project src/AutoShop.App -- 7` (se pueden pasar varios números). Con `-- intermedio` se ejecutan las demostraciones del curso intermedio.
- El proyecto compila con `Nullable` y `TreatWarningsAsErrors`: un aviso es un error.

## Ramas

Cada lección se desarrolla en su rama `features/NN-tema`, creada desde `develop`, con commits pequeños que nombran el concepto. Al terminarla se integra en `develop` y `develop` en `main`.

| Carpeta | Contenido |
|---|---|
| [src/AutoShop.Store/](src/AutoShop.Store/) | Biblioteca del dominio: vehículos, piezas, clientes y el taller |
| [src/AutoShop.App/Lecciones/Avanzado/](src/AutoShop.App/Lecciones/Avanzado/) | Una clase por lección del curso avanzado (`AvanzadoNN*.cs`) y el menú `CursoAvanzado` |
| [src/AutoShop.App/Lecciones/Intermedio/](src/AutoShop.App/Lecciones/Intermedio/) | Las lecciones del curso intermedio, tal como quedaron |
| [tests/AutoShop.Tests/](tests/AutoShop.Tests/) | Pruebas unitarias xUnit + Moq |
| `Directory.Build.props` / `.targets` / `Directory.Packages.props` | Configuración común y versiones centralizadas de NuGet |

## Contenido

---
