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
- La herramienta nativa (lección 18): `dotnet publish src/AutoShop.Cli -c Release` (hace falta el compilador de C++ de la plataforma: Xcode en macOS).
- La API en tiempo real (lección 15): `dotnet run --project src/AutoShop.Api` y abrir http://localhost:5080.
- `dotnet test` incluye los tests de integración (lección 10), que arrancan MySQL en Docker: hace falta Docker en marcha. Sin Docker: `dotnet test --filter Categoria!=Integracion`. Las pruebas de humo (lección 21) no necesitan Docker y pueden apuntar a una API desplegada con `AUTOSHOP_API_URL`.
- El proyecto compila con `Nullable`, `TreatWarningsAsErrors` y `EnforceCodeStyleInBuild`: un aviso, también de estilo, es un error.

## Ramas

Cada lección se desarrolla en su rama `features/NN-tema`, creada desde `develop`, con commits pequeños que nombran el concepto. Al terminarla se integra en `develop` y `develop` en `main`.

| Carpeta | Contenido |
|---|---|
| [src/AutoShop.Store/](src/AutoShop.Store/) | Biblioteca del dominio: vehículos, piezas, clientes y el taller |
| [src/AutoShop.Data/](src/AutoShop.Data/) | Acceso a datos con MySQL (lección 6); esquema en [database/](database/) |
| [src/AutoShop.Externos/](src/AutoShop.Externos/) | Servicios externos por HTTP: cliente tipado con `IHttpClientFactory` y resiliencia (lección 13) |
| [src/AutoShop.Cli/](src/AutoShop.Cli/) | Herramienta de línea de comandos `autoshop` publicada con Native AOT (lección 18) |
| [src/AutoShop.Api/](src/AutoShop.Api/) | API web con minimal APIs y un hub de SignalR; pantalla de la sala de espera en `wwwroot` (lección 15) |
| [src/AutoShop.App/Lecciones/Avanzado/](src/AutoShop.App/Lecciones/Avanzado/) | Una clase por lección del curso avanzado (`AvanzadoNN*.cs`) y el menú `CursoAvanzado` |
| [src/AutoShop.App/Lecciones/Intermedio/](src/AutoShop.App/Lecciones/Intermedio/) | Las lecciones del curso intermedio, tal como quedaron |
| [tests/AutoShop.Tests/](tests/AutoShop.Tests/) | Pruebas unitarias xUnit + Moq |
| [tests/AutoShop.IntegrationTests/](tests/AutoShop.IntegrationTests/) | Pruebas de integración con MySQL en Docker (Testcontainers, lección 10), permisos y pruebas de humo de la API (lección 21) |
| [benchmarks/AutoShop.Benchmarks/](benchmarks/AutoShop.Benchmarks/) | Mediciones con BenchmarkDotNet (lección 5) |
| `Directory.Build.props` / `.targets` / `Directory.Packages.props` | Configuración común y versiones centralizadas de NuGet |
| `.editorconfig` | Convención de estilo comprobada al compilar (lección 20) |

## Contenido

1. [Delegados](#1-delegados)

2. [Eventos](#2-eventos)

3. [Expresiones lambda](#3-expresiones-lambda)

4. [Covarianza y contravarianza](#4-covarianza-y-contravarianza)

5. [Rendimiento](#5-rendimiento)

6. [Base de datos MySQL](#6-base-de-datos-mysql)

7. [Programación asíncrona](#7-programación-asíncrona)

8. [Inmutabilidad](#8-inmutabilidad)

9. [Patrón Result](#9-patrón-result)

10. [Tests de integración](#10-tests-de-integración)

11. [IDisposable](#11-idisposable)

12. [yield](#12-yield)

13. [HttpClient](#13-httpclient)

14. [Localización e idiomas](#14-localización-e-idiomas)

15. [SignalR](#15-signalr)

16. [Comparar objetos](#16-comparar-objetos)

17. [Logs](#17-logs)

18. [Native AOT](#18-native-aot)

19. [Thread pool starvation](#19-thread-pool-starvation)

20. [var o tipo concreto](#20-var-o-tipo-concreto)

21. [Utilidad de los tests de integración](#21-utilidad-de-los-tests-de-integración)

22. [ValueTask](#22-valuetask)

23. [Channels](#23-channels)

24. [Qué hace la CPU con código síncrono y asíncrono](#24-qué-hace-la-cpu-con-código-síncrono-y-asíncrono)

---

## 1. Delegados

Un delegado es un **tipo** cuyos valores son métodos con una firma concreta. `ReglaInspeccion` (`string? (VehiculoMotorizado)`) convierte cada regla del taller en un valor que se guarda, se combina y se pasa como parámetro. Con eso, `ServicioInspeccion` ya no recibe los defectos escritos: los descubre ejecutando las reglas de un `Inspector`.

Demostración en [Avanzado01Delegados.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado01Delegados.cs) · pruebas en [DelegadosTests.cs](tests/AutoShop.Tests/Avanzado/DelegadosTests.cs).

| Dónde | Qué muestra |
|---|---|
| [ReglaInspeccion.cs](src/AutoShop.Store/Inspeccion/ReglaInspeccion.cs) | El tipo delegado, reglas estáticas (`Target` es `null`) y una de instancia (`LimiteVelocidad.Revisar`, `Target` es el objeto) |
| [Inspector.cs](src/AutoShop.Store/Inspeccion/Inspector.cs) | Un delegado **multicast** con `+=` / `-=`; recoge todos los resultados con `GetInvocationList()` |
| `ServicioInspeccion.Inspeccionar(matricula, inspector, email)` | Los defectos salen de las reglas; el servicio no sabe cuáles hay |
| `CursoAvanzado` | El propio menú del curso es una lista de `Func<Task>` |

Matices respecto al artículo: un delegado no es un "puntero a función" sino un objeto (`MulticastDelegate`) que guarda el método y su `Target`; un multicast con retorno solo devuelve el del **último** método; y los delegados son inmutables, `+=` crea uno nuevo. `Func`/`Action`/`Predicate` bastan casi siempre, pero dos delegados con la misma firma siguen siendo tipos distintos.

| Regla | Error |
|---|---|
| Método con otro tipo de retorno | CS0407 |
| Ninguna sobrecarga encaja con la firma | CS0123 |
| `Func<…>` asignado a `ReglaInspeccion` | CS0029 |
| Method group a un tipo que no es delegado | CS0428 |
| Pasar el resultado de la llamada en vez del método | CS0149 |

---

## 2. Eventos

Un evento es un delegado con una restricción: desde fuera de la clase solo se puede hacer `+=` y `-=`. Así la `ColaTaller` avisa de cada llegada o atención sin conocer a quien escucha (la pantalla de turnos, un SMS…), y nadie puede borrar a los demás suscriptores ni lanzar el evento por ella.

Demostración en [Avanzado02Eventos.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado02Eventos.cs) · pruebas en [EventosTests.cs](tests/AutoShop.Tests/Avanzado/EventosTests.cs).

| Dónde | Qué muestra |
|---|---|
| `ColaTaller.VehiculoLlegado` / `VehiculoAtendido` | Eventos `EventHandler<TArgs>` lanzados con `?.Invoke` después de cambiar el estado |
| `ColaTaller.ColaLlena` | Accesores `add` / `remove` propios: el mismo manejador no se suscribe dos veces |
| `ServicioInspeccion.InspeccionCompletada` | Publica cada `InformeInspeccion` |
| [EventosTaller.cs](src/AutoShop.Store/Eventos/EventosTaller.cs) | Los `EventArgs` del taller, inmutables |
| [PanelTurnos.cs](src/AutoShop.Store/Eventos/PanelTurnos.cs) | Suscriptores; el panel se desuscribe en `Dispose` para no quedar retenido por la cola |

Matices respecto al artículo: se usa `EventHandler<TArgs>` en lugar de un delegado propio por evento; los manejadores se ejecutan de forma síncrona y en orden, y si uno lanza una excepción los siguientes no se ejecutan; una lambda no se puede desuscribir si no se guardó en una variable; y el editor mantiene vivos a sus suscriptores hasta que se desuscriben.

| Regla | Error |
|---|---|
| Asignar (`=`) o invocar un evento desde fuera | CS0079 |
| Invocar un evento con `add`/`remove` propios, incluso dentro de la clase | CS0079 |
| Lambda con un solo parámetro para un `EventHandler<T>` | CS1593 |

---

## 3. Expresiones lambda

Una lambda es un método sin nombre escrito donde se usa. No tiene tipo propio: se convierte en un **delegado** (`Func`, `Action`, `ReglaInspeccion`…) o en un **árbol de expresión** (`Expression<Func<…>>`) según el destino. El catálogo gana un buscador, `FiltroOfertas`, que guarda cada condición como árbol, las une con `&&` y compila el resultado una sola vez.

Demostración en [Avanzado03Lambdas.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado03Lambdas.cs) · pruebas en [LambdasTests.cs](tests/AutoShop.Tests/Avanzado/LambdasTests.cs).

| Dónde | Qué muestra |
|---|---|
| [FiltroOfertas.cs](src/AutoShop.Store/Busqueda/FiltroOfertas.cs) | Lambdas que capturan parámetros (closures), árboles combinados con un `ExpressionVisitor`, `Compile()` en caché |
| `Catalogo.Buscar(filtro)` | El catálogo filtra con esas condiciones |
| `ReglasInspeccion` | Lambdas `static`: no pueden capturar, el delegado se reutiliza |
| Paso 2 de la demostración | Un closure lee la variable al ejecutarse; la trampa del `for` frente al `foreach` |

Matices respecto al artículo: las lambdas no son parte de LINQ (LINQ las usa); capturar una variable la mueve a un objeto oculto y la lambda lee su valor **al ejecutarse**; desde C# 10 tienen tipo natural (`var f = (int x) => x * 2;`) y desde C# 12 parámetros con valor por defecto.

| Regla | Error |
|---|---|
| Lambda `static` que captura | CS8820 |
| `var` con una lambda sin tipos en los parámetros | CS8917 |
| Lambda de bloque como `Expression<…>` | CS0834 |
| `break` dentro de una lambda para salir del bucle de fuera | CS1632 |

---

## 4. Covarianza y contravarianza

Si `Moto` es un `VehiculoMotorizado`, ¿un `X<Moto>` es un `X<VehiculoMotorizado>`? Con `out T` (covarianza) sí, porque `T` solo sale; con `in T` (contravarianza) es al revés: `X<VehiculoMotorizado>` sirve como `X<Moto>`, porque `T` solo entra. Solo interfaces y delegados genéricos pueden ser variantes, y solo con tipos por referencia.

Demostración en [Avanzado04Varianza.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado04Varianza.cs) · pruebas en [VarianzaTests.cs](tests/AutoShop.Tests/Avanzado/VarianzaTests.cs).

| Dónde | Qué muestra |
|---|---|
| `IGarajeLectura<out T>` (curso intermedio) | Un garaje de motos se lee como garaje de vehículos |
| [Revision.cs](src/AutoShop.Store/Inspeccion/Revision.cs) | `IRevision<in T>`: `RevisionGeneral` (de vehículos) sirve para un `Garaje<Moto>`; `ComparadorPorPotencia` ordena una `List<Moto>` |
| `Garaje<T>.RevisarTodos(IRevision<T>)` | Acepta revisiones del tipo exacto o de un tipo base |
| Pasos 3 a 5 | `Func<out T>` y `Action<in T>`, varianza de method groups, la covarianza **insegura** de los arrays (`ArrayTypeMismatchException`) y los retornos covariantes de C# 9 |

Matiz respecto al artículo: los arrays son covariantes desde antes de los genéricos y lo comprueban en ejecución; `List<T>` es invariante porque tiene `Add`, pero `IReadOnlyList<out T>` no.

| Regla | Error |
|---|---|
| `in T` usado como retorno, o `out T` como parámetro | CS1961 |
| `in`/`out` en una clase | CS1960 |
| `IRevision<Moto>` asignado a `IRevision<VehiculoMotorizado>` | CS0029 |
| `List<int>` como `IEnumerable<object>` | CS0266 |

---

## 5. Rendimiento

Primero se mide, después se optimiza el camino caliente y se comprueba con tests que la versión rápida hace lo mismo. Aquí se optimizan dos piezas que se ejecutan en cada búsqueda e inspección: normalizar una matrícula (clave del repositorio) y recorrer las reglas del `Inspector`.

```bash
dotnet run -c Release --project benchmarks/AutoShop.Benchmarks -- --filter '*'
```

Demostración en [Avanzado05Rendimiento.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado05Rendimiento.cs) · benchmarks en [benchmarks/AutoShop.Benchmarks](benchmarks/AutoShop.Benchmarks/) · pruebas en [RendimientoTests.cs](tests/AutoShop.Tests/Avanzado/RendimientoTests.cs).

| Dónde | Antes | Después |
|---|---|---|
| `Patrones.NormalizarMatricula` | `Regex.Match` + grupos + `ToUpperInvariant` | `ReadOnlySpan<char>`, `SearchValues<char>` y `string.Create` con estado y lambda `static` |
| `Inspector.Revisar` / `TotalReglas` | `GetInvocationList()` (un array nuevo) + `Cast<T>()` | `Delegate.EnumerateInvocationList` (.NET 9, enumerador struct) |

Resultados en un Apple M2, .NET 11, BenchmarkDotNet 0.15.8 (`ShortRun`, en proceso):

| Benchmark | Media | Memoria por operación |
|---|---:|---:|
| Matrícula válida con regex | 141,0 ns | 640 B |
| Matrícula válida con spans | 12,6 ns | 40 B (solo el resultado) |
| Matrícula inválida con regex | 13,8 ns | 0 B |
| Matrícula inválida con spans | 3,3 ns | 0 B |
| Reglas con `GetInvocationList` | 79,7 ns | 224 B |
| Reglas con `EnumerateInvocationList` | 58,0 ns | 96 B (la lista de defectos) |

Medir también encontró una diferencia de comportamiento: con `IgnoreCase | CultureInvariant` la regex acepta el signo Kelvin `K` (U+212A) como una K; la versión con spans solo acepta ASCII, y un test lo deja documentado.

Notas: BenchmarkDotNet 0.15.8 todavía no reconoce `net11.0` para generar su proyecto aparte, por eso [Program.cs](benchmarks/AutoShop.Benchmarks/Program.cs) usa el toolchain en proceso. `Stopwatch` (paso 1 de la demostración) sirve para una idea aproximada: no calienta el JIT, no repite hasta estabilizar y no mide memoria.

---

## 6. Base de datos MySQL

El repositorio de vehículos deja de vivir solo en memoria. Un proyecto nuevo, [AutoShop.Data](src/AutoShop.Data/), implementa la misma `IRepositorioVehiculos` sobre MySQL con ADO.NET: `ServicioInspeccion` no cambia ni una línea.

```bash
docker compose up -d
export AUTOSHOP_MYSQL="Server=localhost;Port=3306;Database=autoshop;User ID=autoshop;Password=autoshop-dev"
dotnet run --project src/AutoShop.App -- 6
```

Demostración en [Avanzado06MySql.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado06MySql.cs) (sin la variable de entorno se salta) · pruebas en [MapeadorVehiculosTests.cs](tests/AutoShop.Tests/Avanzado/MapeadorVehiculosTests.cs).

| Dónde | Qué muestra |
|---|---|
| [database/schema.sql](database/schema.sql) | `clientes`, `vehiculos` (una tabla para toda la jerarquía, con columna `tipo`) e `inspecciones` |
| [docker-compose.yml](docker-compose.yml) | MySQL 8.4 que carga el esquema al arrancar (credenciales solo de desarrollo) |
| [FilaVehiculo.cs](src/AutoShop.Data/FilaVehiculo.cs) | Fila ↔ dominio; el camión recupera su carga con `Cargar`, así que una fila imposible no crea un objeto imposible |
| [RepositorioVehiculosMySql.cs](src/AutoShop.Data/RepositorioVehiculosMySql.cs) | Conexión por operación (pool), comandos con parámetros, `MySqlDataReader` por posición, transacción en `Registrar`, fechas en UTC |
| Paso 3 de la demostración | Inyección SQL: concatenando, `x' OR '1'='1` devuelve todas las filas; con parámetro, ninguna |

Matices respecto al artículo: se usa **MySqlConnector** en lugar de MySql.Data (asíncrono de verdad, licencia MIT, el que usan Pomelo y Testcontainers); no se guarda una conexión abierta en un campo; y la cadena de conexión no está en el código. Los métodos todavía son síncronos: la lección 7 los convierte.

---

## 7. Programación asíncrona

Desde la lección 6 buscar un vehículo es una ida y vuelta a MySQL. Con métodos síncronos el hilo se queda bloqueado esperando; con `async`/`await` el hilo vuelve al pool y el método continúa cuando llega la respuesta. El cambio recorre todo el proyecto ("async all the way"):

| Dónde | Qué cambió |
|---|---|
| `IRepositorioVehiculos` / `INotificador` | `Task` y `CancellationToken` como último parámetro |
| `RepositorioVehiculosMySql` | `OpenAsync`, `ExecuteReaderAsync`, `ReadAsync`, `BeginTransactionAsync`, `await using`; la cancelación llega al driver |
| `RepositorioVehiculosEnMemoria` | `Task.FromResult` / `Task.CompletedTask`: sin `async` ni `Task.Run`, porque no hay nada que esperar. `TryBuscar` pasa a este repositorio (un método async no puede tener `out`, CS1988) |
| `ServicioInspeccion` | `InspeccionarAsync` e `InspeccionarVariasAsync`: `Task.WhenAll` limitado con `SemaphoreSlim` |
| [RepositorioConLatencia.cs](src/AutoShop.Store/Servicios/RepositorioConLatencia.cs) | Decorador con `Task.Delay` que simula la red y cuenta las operaciones simultáneas |
| Lecciones intermedias 18, 30 y 32, dobles de prueba y `Setup` de Moq | Migrados (`ReturnsAsync`, `ThrowsAsync`, `It.IsAny<CancellationToken>()`) |

Demostración en [Avanzado07Asincronia.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado07Asincronia.cs) · pruebas en [AsincroniaTests.cs](tests/AutoShop.Tests/Avanzado/AsincroniaTests.cs). Con 100 ms de latencia, seis inspecciones tardan unos 1.200 ms en secuencia y unos 400 ms con `WhenAll` limitado a 3.

Matices respecto al artículo: asíncrono no es paralelo (una sola tarea no va más rápido; se gana al solapar esperas o al atender más peticiones con los mismos hilos); `Task.Run` es para trabajo de CPU, no para E/S; `await` sobre `WhenAll` relanza solo la primera excepción (todas están en `Exception`); y `async void` solo en manejadores de eventos.

| Regla | Error |
|---|---|
| `await` en un método sin `async` | CS4032 |
| `async` con parámetros `out` / `ref` | CS1988 |
| Llamar a un método asíncrono sin `await` | CS4014 |

---

## 8. Inmutabilidad

Un objeto inmutable no cambia después de crearse; "cambiarlo" es crear otro. Se puede compartir entre hilos sin candados y nadie lo modifica por sorpresa. El taller lo aplica al **presupuesto**: la orden de trabajo sigue siendo editable (se deshace, se rehace), pero lo que recibe el cliente es una foto que ya no cambia.

Demostración en [Avanzado08Inmutabilidad.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado08Inmutabilidad.cs) · pruebas en [InmutabilidadTests.cs](tests/AutoShop.Tests/Avanzado/InmutabilidadTests.cs).

| Dónde | Qué muestra |
|---|---|
| [Presupuesto.cs](src/AutoShop.Store/Presupuestos/Presupuesto.cs) | `record` con `init` y `required`, `ImmutableList<T>`, métodos que devuelven otro presupuesto (`ConLinea`, `ConDescuento`) y validación en el `init` que también se aplica en cada `with` |
| `TarifasTaller.PrecioHora` | `FrozenDictionary`: datos fijos optimizados para leer |
| `OrdenTrabajo.Presupuestar()` | Una foto inmutable de un objeto mutable |
| `InformeInspeccion` | Copia defensiva de los defectos: antes, cambiar la lista original cambiaba el informe ya emitido |

Matices respecto al artículo: `readonly`, `init` y `record` dan inmutabilidad **superficial** (una `List` dentro de un record sigue cambiando); y `IReadOnlyList`/`AsReadOnly` es una vista que impide escribir a quien la recibe, no al dueño (paso 1: `OrdenTrabajo.Tareas` cambia cuando la orden cambia).

| Regla | Error |
|---|---|
| Asignar una propiedad `init` después de crear el objeto | CS8852 |
| Crear sin una propiedad `required` | CS9035 |
| Asignar un campo `readonly` fuera del constructor | CS0191 |
| Asignar una propiedad calculada | CS0200 |

---

## 9. Patrón Result

`Resultado<T>` (curso intermedio) ya representaba "un valor o errores". Ahora se puede **encadenar** como una vía de dos raíles: cada paso se ejecuta solo si el anterior fue bien, y al primer fallo el resultado cambia al raíl de error sin más `if`. La inspección gana una versión que no lanza excepciones para los fallos esperables del negocio.

Demostración en [Avanzado09PatronResult.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado09PatronResult.cs) · pruebas en [PatronResultTests.cs](tests/AutoShop.Tests/Avanzado/PatronResultTests.cs).

| Dónde | Qué muestra |
|---|---|
| [Railway.cs](src/AutoShop.Store/Genericos/Railway.cs) | `Map`, `Bind`, `Ensure`, `Tap`, `Match`, `AResultado` y `BindAsync` / `MapAsync` / `EnsureAsync` |
| `ServicioInspeccion.IntentarInspeccionarAsync` | Leer matrícula → buscar → comprobar que el motor está apagado → registrar; cada caso de error sale por el raíl de error |
| `Resultado<T>` | El contador estático usa `Interlocked`: desde la lección 7 se crean resultados en paralelo |

Matices respecto al artículo: no sustituye a todas las excepciones (Result para lo que quien llama puede resolver; excepciones para bugs e infraestructura); las variantes asíncronas son las que lo hacen práctico; y `Map` frente a `Bind` es la diferencia entre "transformar" y "encadenar algo que puede fallar" (usar `Map` con un paso que devuelve `Resultado` da `Resultado<Resultado<T>>`).

| Regla | Error |
|---|---|
| `Map` con una función que devuelve otro `Resultado` | CS0029 |
| Leer `.Value` (no existe: se usa `Match` o `Exito` + `Valor`) | CS1061 |

---

## 10. Tests de integración

Hasta aquí, `RepositorioVehiculosMySql` solo se probaba por partes: la conversión fila ↔ objeto sin base de datos. Lo que depende de MySQL de verdad (el SQL, los tipos de columna, las claves ajenas, la transacción) no lo comprobaba nadie. Ahora hay un proyecto de tests aparte que arranca **MySQL 8.4 en Docker con Testcontainers**, le aplica el mismo `database/schema.sql` que `docker-compose.yml` y prueba el repositorio y el servicio de inspección contra él.

Demostración en [Avanzado10TestsIntegracion.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado10TestsIntegracion.cs) · pruebas en [tests/AutoShop.IntegrationTests/](tests/AutoShop.IntegrationTests/).

| Dónde | Qué muestra |
|---|---|
| [BaseDeDatosMySql.cs](tests/AutoShop.IntegrationTests/BaseDeDatosMySql.cs) | El contenedor (imagen fijada, puerto aleatorio, se borra solo), un contenedor por ejecución (`ICollectionFixture`) y tablas vacías antes de cada test |
| [RepositorioVehiculosMySqlTests.cs](tests/AutoShop.IntegrationTests/RepositorioVehiculosMySqlTests.cs) | Ida y vuelta de los tres tipos, *upsert*, rollback de la transacción, clave ajena, fechas UTC con microsegundos, cancelación |
| [ServicioInspeccionMySqlTests.cs](tests/AutoShop.IntegrationTests/ServicioInspeccionMySqlTests.cs) | El servicio de extremo a extremo, también con inspecciones en paralelo sobre el pool de conexiones |
| `RepositorioVehiculosMySql.LeerDecimal` | El fallo que encontraron al primer intento: `DECIMAL(6, 1)` devuelve `250.0m`, igual a `250m` pero se imprime "250.0 km/h" |

```bash
dotnet test tests/AutoShop.IntegrationTests          # solo hace falta Docker arrancado
dotnet test --filter Categoria!=Integracion          # todo lo demás, sin Docker
```

Matices respecto al artículo: en lugar de levantar la base de datos con `docker compose` antes de lanzar los tests, el propio test la arranca y la destruye, así es autosuficiente en local y en CI. La imagen va fijada a una versión (con `latest` un test podría romperse sin que cambie nada del código). Y los tests de integración no sustituyen a los unitarios: son más lentos y, cuando fallan, dicen menos de dónde está el problema (la lección 21 vuelve sobre cuándo compensan).

| Regla | Error |
|---|---|
| Pedir `BaseDeDatosMySql` en el constructor sin `[Collection]` ni `IClassFixture` | xUnit1041 (analizador) |
| Ejecutar con Docker parado | `DockerUnavailableException` |

---

## 11. IDisposable

El GC libera memoria cuando quiere; todo lo demás hay que devolverlo en el momento. El taller gana dos recursos que lo necesitan: los **elevadores**, que se reservan y se devuelven (Dispose como "devolver lo prestado", también si la reparación lanza), y el **diario del taller**, que escribe en un fichero con búfer y sigue el patrón completo para clases heredables, síncrono y asíncrono.

Demostración en [Avanzado11IDisposable.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado11IDisposable.cs) · pruebas en [IDisposableTests.cs](tests/AutoShop.Tests/Avanzado/IDisposableTests.cs).

| Dónde | Qué muestra |
|---|---|
| [ElevadoresTaller.cs](src/AutoShop.Store/Recursos/ElevadoresTaller.cs) | Clase sellada dueña de un `SemaphoreSlim`: `Dispose` sencillo, idempotente, `ObjectDisposedException.ThrowIf`; la reserva se devuelve una sola vez aunque se libere desde varios hilos (`Interlocked.Exchange`) |
| [DiarioTaller.cs](src/AutoShop.Store/Recursos/DiarioTaller.cs) | `Dispose(bool)` + `DisposeAsyncCore()` virtuales, `GC.SuppressFinalize`, propiedad del `Stream` (`dejarAbierto`), y `DiarioJornada`, que escribe el cierre antes de que la base cierre el fichero |
| `PanelTurnos` (lección 2) y `RepositorioVehiculosMySql` (lección 6) | Dispose para desuscribirse de eventos; `await using` con conexiones y lectores |

Matices respecto al artículo: el finalizador no es parte normal del patrón (solo para recursos no administrados propios, y hoy se envuelven en un `SafeHandle`); la demostración enseña que el GC lo ejecuta cuando decide, no cuando se deja de usar el objeto. Una clase sellada con recursos administrados solo necesita un `Dispose()` sencillo; el `Dispose(bool)` virtual es para las que se heredan.

| Regla | Error |
|---|---|
| `using` con un tipo que no es `IDisposable` | CS1674 |
| `await using` con un tipo que solo es `IDisposable` | CS8417 |
| Reasignar la variable de un `using` | CS1656 |
| Sobrescribir `Dispose()` en lugar de `Dispose(bool)` | CS0506 |

---

## 12. yield

El curso intermedio ya presentó `yield` (ejecución diferida y validar fuera del iterador). Aquí se lleva al taller y un paso más allá: una **agenda** cuyos huecos libres son una secuencia infinita, un iterador que lee el diario y libera el fichero aunque se corte el recorrido, y **secuencias asíncronas** (`IAsyncEnumerable`) que traen las matrículas de MySQL fila a fila y devuelven cada inspección en cuanto está.

Demostración en [Avanzado12Yield.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado12Yield.cs) · pruebas en [YieldTests.cs](tests/AutoShop.Tests/Avanzado/YieldTests.cs) y en los tests de integración.

| Dónde | Qué muestra |
|---|---|
| [AgendaTaller.cs](src/AutoShop.Store/Agenda/AgendaTaller.cs) | `HuecosLibres` infinita (siempre con `Take`/`First`), `HuecosDelDia` con `yield break`, validación en el método y el iterador en una función local |
| `DiarioTaller.LeerAnotaciones` | Un `using` dentro del iterador: `First()` o `break` liberan el enumerador y cierran el fichero; un `MoveNext` a mano sin `Dispose`, no |
| `RepositorioVehiculosMySql.MatriculasAsync` | `async` + `yield`: cada fila en cuanto llega, `[EnumeratorCancellation]`, conexiones liberadas al cortar (probado con 150 cortes, más que el pool) |
| `ServicioInspeccion.InspeccionarFlotaAsync` | Consume una secuencia asíncrona y produce otra de `Resultado<InformeInspeccion>`: un vehículo que falla no corta la secuencia y un `break` deja de inspeccionar |

Matices respecto al artículo: la ventaja no es solo memoria, es poder parar; y cada recorrido vuelve a ejecutar el iterador, así que si lee de fuera, recorrerlo dos veces es hacer el trabajo dos veces.

| Regla | Error |
|---|---|
| `yield` dentro de una lambda | CS1621 |
| `return valor` en un iterador (se usa `yield break`) | CS1622 |
| `yield` dentro de un `finally` | CS1625 |
| `await foreach` sobre una `List` | CS8415 |
| Iterador asíncrono con `CancellationToken` sin `[EnumeratorCancellation]` | CS8425 |

---

## 13. HttpClient

El taller consulta las **campañas de revisión** de los fabricantes a un servicio externo. Como con MySQL, el dominio define lo que necesita (`ICatalogoCampanas`, en `Store/Campanas`) y un proyecto nuevo, **AutoShop.Externos**, lo implementa con un cliente HTTP tipado registrado con `IHttpClientFactory` y la resiliencia estándar de Microsoft (reintentos, timeouts y circuit breaker sobre Polly v8).

Demostración en [Avanzado13HttpClient.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado13HttpClient.cs) · pruebas en [HttpClientTests.cs](tests/AutoShop.Tests/Avanzado/HttpClientTests.cs).

| Dónde | Qué muestra |
|---|---|
| [ClienteCampanasHttp.cs](src/AutoShop.Externos/ClienteCampanasHttp.cs) | Cliente tipado: recibe el `HttpClient`, escapa la URL, `ResponseHeadersRead`, 404 → lista vacía, otros errores → `HttpRequestException`, JSON con `JsonSerializerContext` (sin reflexión, apto para Native AOT) |
| [ServiciosExternos.cs](src/AutoShop.Externos/ServiciosExternos.cs) | `AddHttpClient<ICatalogoCampanas, ClienteCampanasHttp>` + `AddStandardResilienceHandler`, y la barra final de `BaseAddress` |
| [Campanas.cs](src/AutoShop.Store/Campanas/Campanas.cs) | `ServicioCampanas`: avisa al propietario si hay campañas, sin saber que detrás hay HTTP |
| [ManejadorHttpFalso.cs](tests/AutoShop.Tests/Dobles/ManejadorHttpFalso.cs) | Probar el cliente sin red, y el registro real cambiando solo el último manejador: dos 503 se reintentan, un 400 no |

Matices respecto al artículo: `new HttpClient()` por petición agota los puertos (conexiones en `TIME_WAIT`) y un `HttpClient` estático para siempre no se entera de los cambios de DNS; la factoría recicla los manejadores. Los reintentos ya no se escriben a mano, y solo son seguros en operaciones idempotentes.

| Regla | Error |
|---|---|
| `http.Timeout = 5` (es un `TimeSpan`) | CS0029 |
| `BaseAddress` sin barra final + ruta relativa | se pierde el último segmento (en ejecución) |

---

## 14. Localización e idiomas

Los avisos del taller llegan ahora a cada cliente **en su idioma**: palabras, fechas y números. Los textos están en recursos `.resx` (español como idioma neutro, satélites en inglés y portugués) y se formatean con el idioma del destinatario (`Cliente.Idioma`, guardado en MySQL), no con el de la máquina que los genera. Para eso el proyecto deja el modo invariante: `InvariantGlobalization` pasa a `false`.

Demostración en [Avanzado14Localizacion.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado14Localizacion.cs) · pruebas en [LocalizacionTests.cs](tests/AutoShop.Tests/Avanzado/LocalizacionTests.cs).

| Dónde | Qué muestra |
|---|---|
| [Textos/](src/AutoShop.Store/Textos/) | `Mensajes.resx`, `.en.resx`, `.pt.resx`; la clase `Mensajes` la genera MSBuild al compilar (sin `.Designer.cs` en el repositorio) |
| [TextosTaller.cs](src/AutoShop.Store/Textos/TextosTaller.cs) | `GetString(clave, cultura)` por destinatario (no la cultura estática de la clase generada), cadena de *fallback* pt-BR → pt → neutro, y `Euros()`: la moneda es del importe, no del lector |
| `ServicioInspeccion`, `ServicioCampanas`, `Presupuesto.Resumen` | Avisos y totales en el idioma del cliente |
| `Cliente.Idioma` + columna `clientes.idioma` | Se guarda el nombre de la cultura (`pt-PT`) y vuelve como `CultureInfo.GetCultureInfo` |
| `Pieza.Describir(IFormatProvider?)` | Quien muestra el texto decide la cultura |

Un hallazgo: al activar las culturas, **cuatro tests fallaban** ejecutados con `LC_ALL=de_DE.UTF-8` o `tr_TR.UTF-8` (la `/` de `dd/MM/yyyy` es "el separador de fecha de la cultura" y los decimales salían con coma). Ahora la suite pasa igual con cualquier cultura de máquina, y hay tests que comprueban que cada traducción usa los mismos marcadores `{n}` que el original.

Matices respecto al artículo: el artículo localiza según `Accept-Language` (la cultura de la petición); un aviso por correo va en el idioma de quien lo recibe. Datos entre máquinas (CSV, JSON) se parsean con `InvariantCulture`: `decimal.Parse("150.5")` en es-ES da 1505. Y si ya tenías la base de datos de la lección 6 creada: `docker compose down -v` para recrearla con la columna nueva.

| Regla | Error |
|---|---|
| Usar la clase generada `Mensajes` fuera de AutoShop.Store (es `internal`) | CS0122 |
| Reasignar `CultureInfo.InvariantCulture` | CS0200 |
| Pedir `es-ES` con `InvariantGlobalization=true` | `CultureNotFoundException` (en ejecución) |

---

## 15. SignalR

El taller pasa a vivir en un servidor: **AutoShop.Api** (minimal APIs + SignalR). Las acciones llegan por HTTP (un vehículo entra en la cola, pasa a boxes, se inspecciona) y las notificaciones salen al momento a quien esté conectado: la pantalla de la sala de espera ve los turnos, y el propietario que **sigue su matrícula** recibe el resultado de su inspección (y nadie más).

Demostración en [Avanzado15SignalR.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado15SignalR.cs) (arranca la API dentro del proceso y conecta dos clientes .NET) · pruebas en [SignalRTests.cs](tests/AutoShop.Tests/Avanzado/SignalRTests.cs).

| Dónde | Qué muestra |
|---|---|
| [TallerHub.cs](src/AutoShop.Api/TiempoReal/TallerHub.cs) | Hub fuertemente tipado (`Hub<IClienteTaller>`), grupos por matrícula, `HubException` con un mensaje que sí llega al cliente, DTOs como contrato |
| [PuenteTallerSignalR.cs](src/AutoShop.Api/TiempoReal/PuenteTallerSignalR.cs) | Los eventos de dominio de la lección 2 reenviados con `IHubContext` desde un `IHostedService`, que se desuscribe al parar; manejadores `async void` con su propio `try/catch` |
| [TallerEnVivo.cs](src/AutoShop.Api/TallerEnVivo.cs) | La cola y el repositorio en memoria no son seguros entre hilos: acceso en exclusiva con `SemaphoreSlim` (se puede esperar con `await`, a diferencia de `lock`) |
| [ApiTaller.cs](src/AutoShop.Api/ApiTaller.cs) | Endpoints con `TypedResults` (200, 204, 404, 409) y la misma aplicación para `Program`, la demo y los tests |
| [index.html](src/AutoShop.Api/wwwroot/index.html) | El cliente JavaScript: reconexión automática y `textContent` en lugar de `innerHTML` |
| `SignalRTests` | `WebApplicationFactory` + cliente .NET de SignalR sobre el `TestServer`; diez peticiones simultáneas no corrompen la cola |

```bash
dotnet run --project src/AutoShop.Api      # http://localhost:5080
```

Matices respecto al artículo: hub tipado en lugar de nombres de método en strings; por la red viajan DTOs, no objetos de dominio; los grupos deciden quién recibe qué (en producción, además, autenticación: hoy cualquiera puede seguir cualquier matrícula); y con varios servidores hace falta un *backplane* (Redis) o Azure SignalR, porque cada servidor solo conoce sus conexiones.

| Regla | Error |
|---|---|
| `SendAsync` sobre los clientes de un hub tipado | CS1929 |
| Un método de `IClienteTaller` que no devuelve `Task` | `InvalidOperationException` al crear el proxy (en ejecución) |

---

## 16. Comparar objetos

"¿Son iguales?" depende del tipo: por referencia (una entidad como `Coche`), por la regla que decida la clase (`Cliente`: el mismo NIF), por valor generado (records) o a medida para una operación (`IEqualityComparer<T>`). Revisando el dominio con esa lupa aparecieron dos fallos reales: `InformeInspeccion` y `Presupuesto` son records **con una colección dentro**, y la igualdad que genera el compilador compara esa colección por referencia. Dos informes idénticos no eran iguales y un `HashSet` los guardaba dos veces.

Demostración en [Avanzado16CompararObjetos.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado16CompararObjetos.cs) · pruebas en [ComparacionTests.cs](tests/AutoShop.Tests/Avanzado/ComparacionTests.cs).

| Dónde | Qué muestra |
|---|---|
| `InformeInspeccion` / `Presupuesto` | `Equals(T?)` y `GetHashCode` a mano en un record: `SequenceEqual` de la lista y `HashCode` con los mismos datos |
| `Presupuesto.Diferencias` | Comparar dos versiones: líneas emparejadas por concepto (sin distinguir mayúsculas), no por posición |
| [Matricula.cs](src/AutoShop.Store/Matricula.cs) | `IComparable<Matricula>` y operadores `<`, `>`: el orden natural es la antigüedad (letras primero), no el del texto, y es coherente con la igualdad |
| [ComparadoresVehiculos.cs](src/AutoShop.Store/Comparacion/ComparadoresVehiculos.cs) | `MismoModelo` (`IEqualityComparer` con un hash que también ignora mayúsculas) y `PorMarcaYModelo` (`Comparer<T>.Create`) |
| `ComparacionTests` | `Assert.Equivalent` para comparar la estructura en un test sin tocar el `Equals` del dominio |

Matices respecto al artículo: un record no compara el contenido de sus colecciones; `Equals` y `GetHashCode` van siempre juntos (si no, `Dictionary` y `HashSet` fallan en silencio); las claves de un diccionario deben ser inmutables (la demo enseña una que cambia y ya no se encuentra); y una entidad no debe tener igualdad por valor: para "mismo modelo" se pasa un comparador a la operación.

| Regla | Error |
|---|---|
| `==` entre dos `struct` normales | CS0019 |
| `Equals` sin `GetHashCode` en una clase | CS0659 |
| `Equals(R?)` a mano en un record sin `GetHashCode` | CS8851 |
| `Equals(R?)` no virtual en un record heredable | CS8872 |
| Escribir `Equals(object)` en un record | CS0111 |

---

## 17. Logs

El servicio de inspección **registra** lo que hace con `ILogger`: con nivel, categoría, un `EventId` estable y, sobre todo, **propiedades** (`Matricula`, `Aprobado`...) que un sistema de logs puede buscar. Los eventos se declaran con `[LoggerMessage]` (código generado al compilar, sin coste si el nivel está desactivado), cada inspección abre un ámbito con su matrícula, el email se enmascara y la API configura los niveles por categoría en `appsettings.json` y escribe JSON fuera de desarrollo.

Demostración en [Avanzado17Logs.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado17Logs.cs) · pruebas en [LogsTests.cs](tests/AutoShop.Tests/Avanzado/LogsTests.cs).

| Dónde | Qué muestra |
|---|---|
| [RegistroTaller.cs](src/AutoShop.Store/Registro/RegistroTaller.cs) | `[LoggerMessage]` con niveles y `EventId`, ámbito con `LoggerMessage.DefineScope`, `Enmascarar` para no registrar datos personales |
| `ServicioInspeccion` | `ILogger<ServicioInspeccion>?` opcional (por defecto `NullLogger`: nada de lo anterior cambia); el raíl de error del patrón Result también deja rastro |
| [appsettings.json](src/AutoShop.Api/appsettings.json) / `ApiTaller` | Niveles por prefijo de categoría (`AutoShop`, `Microsoft.AspNetCore`) y `AddJsonConsole` fuera de Development |
| `LogsTests` | `FakeLogger`: nivel, `EventId`, mensaje, propiedades estructuradas y ámbitos, y que el email no aparezca entero |

Matices respecto al artículo: plantilla, nunca interpolación (con `$"..."` la propiedad se pierde y el texto se formatea aunque el nivel esté desactivado; la demo lo cuenta). Desde .NET 11, `ILogger` viene en el framework base: el dominio no necesita ningún paquete (añadirlo da NU1510). Los `Console.WriteLine` de `Vehiculo.Inspeccionar()` son del curso intermedio (polimorfismo) y se quedan como estaban.

| Regla | Error |
|---|---|
| Método `[LoggerMessage]` sin `partial` | CS0501 + LOGGEN006 |
| Sin parámetro `ILogger` | LOGGEN004 |
| La plantilla usa un nombre que no es ningún parámetro | LOGGEN010 |

---

## 18. Native AOT

El taller tiene ahora una herramienta de línea de comandos, **`autoshop`**, publicada con **Native AOT**: el código se compila a máquina al publicar, no al ejecutar. El resultado es un único ejecutable de unos 7 MB que no necesita .NET instalado y arranca en unos 25 ms. Usa el mismo dominio que la API: normaliza y ordena matrículas, calcula presupuestos en el idioma pedido y consulta el catálogo de campañas con el cliente HTTP de la lección 13.

```bash
dotnet publish src/AutoShop.Cli -c Release
src/AutoShop.Cli/bin/Release/net11.0/osx-arm64/publish/autoshop presupuesto "Seat León" Frenos=82.5 Aceite=27.5 --descuento 0.1 --idioma en-GB
```

La carpeta `osx-arm64` cambia según la plataforma en la que se publica. Demostración en [Avanzado18NativeAot.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado18NativeAot.cs) · pruebas en [NativeAotTests.cs](tests/AutoShop.Tests/Avanzado/NativeAotTests.cs).

| Dónde | Qué muestra |
|---|---|
| [AutoShop.Cli.csproj](src/AutoShop.Cli/AutoShop.Cli.csproj) | `PublishAot`, `OptimizationPreference=Size` y `StackTraceSupport=false` para un binario pequeño |
| [ComandosTaller.cs](src/AutoShop.Cli/ComandosTaller.cs) | Comandos analizados con patrones de lista (sin librerías basadas en reflexión), códigos de salida 0/1/2 y `TextWriter` inyectados para poder probarlos |
| `AutoShop.Store` / `AutoShop.Externos` | `IsAotCompatible`: los analizadores de recorte y AOT avisan **al compilar** |
| `Reportes.MarcaDesdeDinamico` / `FichaFabricante` | Usan `dynamic` (curso intermedio): ahora lo declaran con `[RequiresDynamicCode]` y `[RequiresUnreferencedCode]`, y el aviso llega a quien los llame |
| `JsonCampanas` (lección 13) | JSON con generación de código: funciona igual con JIT y en AOT |

Matices respecto al artículo:
- AOT se decide por ejecutable, no por solución. La API sigue con JIT (SignalR y el conector de MySQL usan reflexión); a las bibliotecas solo se les pide ser compatibles.
- Lo valioso son los analizadores. Con `TreatWarningsAsErrors`, un uso incompatible no compila, en vez de fallar en producción.
- Se publica un binario por plataforma.
- Hay que probar el **binario publicado**, no solo el código. Con JIT, `--idioma en-GB` respondía en inglés. El binario nativo respondía en español: en .NET 11.0.0, Native AOT no incrusta los ensamblados satélite (`en/`, `pt/`) que llegan por un `ProjectReference`. Un target en `AutoShop.Cli.csproj` los añade.
- La demo mide el arranque del binario nativo frente al mismo `autoshop.dll` ejecutado con `dotnet`.

| Regla (proyecto con `IsAotCompatible`) | Error |
|---|---|
| `JsonSerializer.Serialize(obj)` sin contexto generado | IL2026 + IL3050 |
| `tipo.GetMethod("...")` sobre un `Type` sin `[DynamicallyAccessedMembers]` | IL2070 |
| `Type.GetType(nombre)` con un nombre que no se conoce al compilar | IL2057 |
| Generar código al ejecutar (`Reflection.Emit`, `dynamic`) | IL3050 |

---

## 19. Thread pool starvation

Cuando el código **bloquea** un hilo del thread pool esperando algo asíncrono (`.Result`, `.Wait()`, `GetAwaiter().GetResult()`), ese hilo no hace nada pero tampoco vuelve al pool. Con suficiente carga, el pool se queda sin hilos libres. Las peticiones nuevas, y las continuaciones de las que ya esperaban, quedan en cola. La API va lentísima con la CPU casi ociosa.

La demo lanza 100 búsquedas contra el repositorio con latencia de la lección 7, primero bloqueando y luego con `await`:

| | Tiempo | Hilos del pool | Peor espera de un trabajo nuevo |
|---|---|---|---|
| `.GetAwaiter().GetResult()` | ~730 ms | 2 → 32 | ~580 ms (Hambriento) |
| `await` | ~104 ms | sin cambios | ~1 ms (Sano) |

Con 200 peticiones, la versión que bloquea tardó 38 segundos: el pool añade hilos poco a poco.

Demostración en [Avanzado19ThreadPoolStarvation.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado19ThreadPoolStarvation.cs) · pruebas en [ThreadPoolStarvationTests.cs](tests/AutoShop.Tests/Avanzado/ThreadPoolStarvationTests.cs).

| Dónde | Qué muestra |
|---|---|
| [SondaThreadPool.cs](src/AutoShop.Api/Diagnostico/SondaThreadPool.cs) | `ThreadPoolDiagnostico` encola un trabajo vacío en la cola global (`UnsafeQueueUserWorkItem`, `preferLocal: false`) y mide cuánto tarda en empezar. El resultado se clasifica en Sano, Lento o Hambriento. |
| `SondaThreadPool` | `BackgroundService` de la API que mide cada segundo y registra el evento 1101 si el pool no está sano. Corre en su **propio hilo** (`LongRunning`) para que el hambre que vigila no la deje esperando en la cola. |
| `GET /diagnostico/threadpool` | El estado en el momento, para alertas o balanceadores |
| `TallerEnVivo` (lección 15) | Ya usaba `SemaphoreSlim.WaitAsync` en vez de `lock` + `.Wait()`: nunca bloquea un hilo del pool |

Matices respecto al artículo:
- `ThreadPool.SetMinThreads` alto es una venda. Cada hilo cuesta memoria y cambios de contexto. La solución es no bloquear.
- Desde .NET 6, el pool detecta los bloqueos de `Task.Wait` y `.Result` e inyecta hilos más deprisa, pero el efecto sigue ahí. `Thread.Sleep` y un `lock` largo ni siquiera se detectan.
- Una sonda que depende del pool no ve el hambre del pool. La primera versión de la demo usaba `await` para muestrear y no detectó nada, así que muestreo y sonda bloquean en un hilo dedicado, donde bloquear sí es correcto.

| Regla | Error |
|---|---|
| `await` en un método que no es `async` (la tentación es cambiarlo por `.Result`) | CS4032 |
| `await` dentro de un `lock` | CS1996 |
| Llamar a un método async sin `await` ni guardar el `Task` | CS4014 |

---

## 20. var o tipo concreto

`var` no es `dynamic`: el compilador pone el tipo de la expresión de la derecha y el IL es el mismo. La discusión es de lectura y de mantenimiento. Este proyecto ya escribía el tipo a la izquierda y `new()` a la derecha desde el curso intermedio. Ahora esa convención está **escrita y la comprueba el compilador**:

- [.editorconfig](.editorconfig) activa IDE0008 (usa tipo explícito) e IDE0090 (usa `new()`) como avisos.
- `EnforceCodeStyleInBuild`, en `Directory.Build.props`, hace que esos avisos salgan al compilar.
- Con `TreatWarningsAsErrors`, un `var` fuera de sitio no compila.

Al activarlo salieron 12 usos, y cada uno se resolvió así:

| Caso | Qué se hizo |
|---|---|
| Tests con `var` en deconstrucciones y resultados | Tipo explícito, que además documenta qué devuelve `RevisarTodos` |
| `new Document()` / `new Coche { ... }` | `new()` |
| Lecciones que enseñan precisamente qué infiere `var` (tipo natural de una lambda, rama de un ternario, `dynamic`, tuplas, operadores) | Se quedan con `var` y un `#pragma` que dice por qué, línea a línea |
| La propia lección 20 | Una sección de `.editorconfig` solo para ese archivo |

Demostración en [Avanzado20Var.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado20Var.cs) · pruebas en [ConvencionCodigoTests.cs](tests/AutoShop.Tests/Avanzado/ConvencionCodigoTests.cs). Las pruebas protegen la configuración: si alguien bajase la severidad, la convención dejaría de comprobarse sin que nada fallara.

Lo que enseña la demo:
1. `var` toma el tipo **estático**: `Buscar` devuelve `VehiculoMotorizado?` aunque el objeto sea un `Coche`, y `var horas = 7 / 2` es `int`.
2. El tipo explícito es un **contrato**: `IReadOnlyList<T>` frente a `List<T>` cambia qué se puede hacer y qué sobrecarga se elige.
3. El argumento más fuerte es un **cambio de tipo silencioso**. Si `Buscar` pasa a `BuscarAsync` y se olvida el `await`, con `var` sigue compilando: la variable es un `Task`, nunca es `null`, y el código dice "existe" para una matrícula que no existe. Con el tipo explícito es CS0029 en esa línea.
4. `var` declara la variable como **anulable** (`string?`): asignarle `null` no avisa.

Matiz respecto al artículo: lo importante es que haya una convención y que la compruebe la máquina. "`var` cuando el tipo es evidente" también se puede expresar en `.editorconfig`. Lo que no se defiende es la mezcla.

| Regla | Error |
|---|---|
| `var cliente = null;` | CS0815 |
| `var cliente;` | CS0818 |
| `var horas = { 1, 2 };` | CS0820 |
| `var total = 0; total += presupuesto.Total;` | CS0266 |
| Tipo explícito y `await` olvidado | CS0029 |
| `string matricula = ...; matricula = null;` | CS8600 |
| `var` fuera de las excepciones (convención del proyecto) | IDE0008 |

---

## 21. Utilidad de los tests de integración

La tesis del artículo es que hacen falta los dos tipos de tests. Los unitarios prueban la lógica con dobles. Los de integración prueban que el sistema **funciona donde se ejecuta**. Su ejemplo es que los unitarios pasan, se despliega, y la aplicación no tiene permiso sobre una tabla. Aquí ese ejemplo **pasó de verdad**.

Hasta ahora los tests de integración se conectaban a MySQL con el usuario dueño del esquema. Se añadió [database/permisos.sql](database/permisos.sql), con un usuario de aplicación `autoshop_app` y los permisos justos, y los tests pasaron a conectarse con él:

| | Tests unitarios | Tests de integración |
|---|---|---|
| Primer borrador de permisos (SELECT en `vehiculos` y `clientes`, INSERT en `inspecciones`) | 378 ✓ | **13 de 18 ✗**: `INSERT, UPDATE command denied ... for table 'vehiculos'` |
| Permisos derivados del SQL real (`INSERT ... ON DUPLICATE KEY UPDATE` necesita también UPDATE) | 378 ✓ | 18 ✓ |

Sin esos tests, el fallo habría salido en producción con el primer vehículo registrado.

| Dónde | Qué muestra |
|---|---|
| [permisos.sql](database/permisos.sql) | Usuario de aplicación: SELECT, INSERT y UPDATE en `clientes` y `vehiculos`; SELECT e INSERT en `inspecciones`. Sin DELETE, sin reescribir el historial y sin DDL. `docker-compose.yml` lo ejecuta tras el esquema. |
| [BaseDeDatosMySql.cs](tests/AutoShop.IntegrationTests/BaseDeDatosMySql.cs) | El contenedor se administra como root (esquema, usuarios, limpieza), pero `CadenaConexion`, la que usan los repositorios, es la de `autoshop_app` |
| [PermisosMySqlTests.cs](tests/AutoShop.IntegrationTests/PermisosMySqlTests.cs) | Lo que la aplicación no necesita lo rechaza la base de datos (DELETE, UPDATE del historial, DROP, ALTER, CREATE, `mysql.user`), y `SHOW GRANTS` debe dar la lista **exacta**, para que un permiso de más se tenga que explicar |
| [Despliegue/](tests/AutoShop.IntegrationTests/Despliegue/) | Pruebas de humo de la API (pantalla, cola, diagnóstico, 404, negociación de SignalR). Se ejecutan en memoria por defecto, o contra un entorno real con `AUTOSHOP_API_URL`. |

```bash
dotnet test tests/AutoShop.IntegrationTests --filter Categoria=Humo
AUTOSHOP_API_URL=http://localhost:5080 dotnet test tests/AutoShop.IntegrationTests --filter Categoria=Humo
```

El artículo describe dos maneras de probar un entorno. Una es un proyecto aparte que se lanza tras desplegar. La otra son pruebas en el pipeline contra el despliegue nuevo antes de pasarle tráfico (blue/green). Con el objetivo configurable, las mismas pruebas sirven para las dos. En CI se ejecutan en memoria con cada cambio, así que no se quedan desfasadas, y el pipeline las repite contra el entorno.

Demostración en [Avanzado21UtilidadTestsIntegracion.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado21UtilidadTestsIntegracion.cs). Lanza la API dos veces con el mismo código: una sin `wwwroot`, como una publicación incompleta, y otra con él. Pasa las mismas comprobaciones a las dos y solo la segunda sirve la pantalla. Con `AUTOSHOP_MYSQL` intenta además un DELETE y un DROP como `autoshop_app` y muestra el rechazo.

Matices respecto al artículo:
- "Solo tests de integración" es tentador en un proyecto pequeño, pero un fallo dice que algo va mal, no qué. Aquí hay 378 tests unitarios en menos de medio segundo y 32 de integración en segundos, cada uno con su papel.
- Las pruebas contra un entorno compartido deben ser de solo lectura o sin efectos.
- Con un contenedor local creado antes de esta lección, los scripts de inicio no se vuelven a ejecutar. Hay que hacer `docker compose down` y luego `up`.

| Regla | Error |
|---|---|
| Un parámetro de constructor del test que ningún fixture proporciona | xUnit1041 |
| Un fixture cuyo constructor pide algo que xUnit no sabe dar | En ejecución: *unresolved constructor arguments* |

---

## 22. ValueTask

`Task<T>` es una clase: cada llamada crea un objeto en el heap, aunque el resultado ya estuviera listo. `ValueTask<T>` es un struct que lleva dentro el resultado, si ya está, o un `Task` cuando hay que esperar. Compensa cuando el método **casi siempre termina sin esperar**, y en el taller hay un caso así: las campañas de revisión de un modelo cambian pocas veces al día, y se pregunta por los mismos modelos una y otra vez.

- `ICatalogoCampanas.BuscarAsync` pasa a devolver `ValueTask<T>`. Quien llama sigue haciendo `await`; los tests que necesitan un `Task` usan `.AsTask()`.
- [CatalogoCampanasEnCache.cs](src/AutoShop.Store/Campanas/CatalogoCampanasEnCache.cs) es una caché con caducidad (`TimeProvider`). Un acierto devuelve el resultado **dentro** del `ValueTask`, sin reservar memoria. Además:
  - Ante cien peticiones simultáneas del mismo modelo con la caché vacía, se hace **una sola** consulta: se publica una promesa (`TaskCompletionSource`) antes de llamar.
  - Los errores no se guardan.
  - Quien cancela deja de esperar, pero no cancela la consulta para los demás (`WaitAsync`).
- `AddCatalogoCampanas(..., cache: TimeSpan.FromMinutes(5))` la registra como singleton. El cliente HTTP tipado se pide a la factoría solo en cada fallo de caché, para no quedarse capturado.
- En `.editorconfig` se activa **CA2012**, que no viene activada por defecto: un `ValueTask` mal usado no compila.

Demostración en [Avanzado22ValueTask.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado22ValueTask.cs) · pruebas en [ValueTaskTests.cs](tests/AutoShop.Tests/Avanzado/ValueTaskTests.cs). Una de las pruebas comprueba con `GC.GetAllocatedBytesForCurrentThread` que 1.000 aciertos reservan **0 bytes**.

Benchmark (`dotnet run -c Release --project benchmarks/AutoShop.Benchmarks -- --filter '*CacheCampanas*'`, Apple M2, ShortRun):

| Método | Tiempo | Memoria |
|---|---|---|
| `Task.FromResult` solo | 11,4 ns | 72 B |
| Devolver siempre el mismo `Task<T>` guardado | 4,8 ns | 0 B |
| Acierto de caché con la interfaz en `Task<T>` | 60,5 ns | 72 B |
| **Acierto de caché con `ValueTask<T>`** | **40,9 ns** | **0 B** |

Matices respecto al artículo:
- `ValueTask` no es "un `Task` más rápido". Si el método casi siempre espera de verdad, como una llamada HTTP sin caché, no gana nada. Además tiene reglas: esperarlo una vez, no leer `.Result` antes de que termine, y usar `.AsTask()` para combinarlo o guardarlo. Por eso `Task<T>` sigue siendo lo normal.
- Si el resultado se repite siempre, guardar el `Task<T>` completado también evita la reserva, como muestra la segunda fila. `ValueTask` gana cuando el resultado cambia de una llamada a otra.
- Lo caro de un acierto no es el `Task`, sino buscar en el diccionario (unos 40 ns). Los 72 bytes importan por volumen: menos basura significa menos recolecciones.

| Regla | Error |
|---|---|
| Guardar un `ValueTask` y esperarlo dos veces | CA2012 |
| `.Result` de un `ValueTask` que puede no haber terminado | CA2012 |
| Llamarlo y descartarlo sin esperarlo | CA2012 |
| `Task.WhenAll` con `ValueTask` (solución: `.AsTask()`) | CS1503 |

---

## 23. Channels

Hasta ahora una inspección pedida por la API se hacía **dentro** de la petición: el cliente esperaba a la inspección, al guardado y al aviso. Ahora la API solo **encola** la solicitud y responde `202 Accepted`. Un trabajador en segundo plano las va sacando, y el resultado llega a las pantallas por SignalR (lección 15), como antes.

```bash
curl -i -X POST http://localhost:5080/inspecciones/1234-bcd/cola -H "Content-Type: application/json" -d '{"email":"ana@example.com","defectos":["Frenos"]}'
```

| Dónde | Qué muestra |
|---|---|
| [ColaInspecciones.cs](src/AutoShop.Store/Canales/ColaInspecciones.cs) | `Channel.CreateBounded` con `FullMode = Wait`. `TryEncolar` no espera y es para la API; `EncolarAsync` espera hueco y es para productores que pueden esperar. También `Cerrar`, `Terminada` y `Pendientes`. |
| `ProcesadorInspecciones` | N trabajadores leyendo con `ReadAllAsync` del mismo canal. Cada solicitud la procesa uno solo, y un fallo se informa sin parar al trabajador. |
| [TrabajadorInspecciones.cs](src/AutoShop.Api/Inspecciones/TrabajadorInspecciones.cs) | El consumidor de la API (`BackgroundService`). Al parar, cierra la cola y termina lo pendiente. |
| `POST /inspecciones/{matricula}/cola` | `202 Accepted` con la posición en la cola, `404` si el vehículo no existe y `503` con `Retry-After: 5` si la cola está llena (capacidad en `Inspecciones:Capacidad`) |

Demostración en [Avanzado23Channels.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado23Channels.cs) · pruebas en [ChannelsTests.cs](tests/AutoShop.Tests/Avanzado/ChannelsTests.cs).

| Demo | Resultado |
|---|---|
| 20 solicitudes con una cola de 5 plazas y un consumidor lento | La cola nunca pasa de 5: el productor va al ritmo del consumidor (contrapresión) |
| 20 inspecciones de 40 ms | 1 trabajador: ~820 ms · 4 trabajadores: ~210 ms |
| Tiempo hasta que el consumidor se entera de que hay trabajo | `ConcurrentQueue` con sondeo cada 50 ms: ~27 ms de media · `Channel` con `await`: ~0,4 ms |
| Cerrar con solicitudes pendientes | No acepta más, pero procesa las 6 que tenía |

Matices respecto al artículo:
- La cola debería estar acotada casi siempre. Un canal sin límite convierte un pico de carga en memoria que crece sin fin. Con límite, el productor se entera en el momento y la API puede responder 503.
- `FullMode = Wait` no pierde nada. `DropOldest` y `DropNewest` sirven para datos que caducan, como las lecturas de un sensor, no para inspecciones.
- `Channel` vive **en memoria**: si el proceso se cae, lo encolado se pierde. El trabajo que no puede perderse necesita una cola persistente (RabbitMQ, Service Bus) o el patrón outbox.

| Regla | Error |
|---|---|
| Leer desde un `ChannelWriter` (escritor y lector son tipos distintos) | CS1061 |
| `await foreach` directamente sobre un `ChannelReader` (hay que usar `ReadAllAsync()`) | CS8411 |
| Descartar el `ValueTask` de `WriteAsync` | CA2012 |

---

## 24. Qué hace la CPU con código síncrono y asíncrono

El artículo explica sin medirlo que una petición pasa casi todo su tiempo **esperando** (base de datos, red) y que esperar no usa CPU. Con código síncrono, el hilo se queda parado. Con `await`, el hilo vuelve al pool y el sistema operativo avisa al terminar (epoll en Linux, kqueue en macOS, IOCP en Windows). Aquí **se mide**: la demo levanta un Kestrel de verdad y lanza 200 peticiones a la vez contra cuatro versiones de un endpoint. Para cada una toma la CPU y los hilos del proceso con `InstantaneaProceso`, desde un hilo propio, como aprendimos en la lección 19.

Resultados en un Apple M2 (8 núcleos), con 100 ms de espera o 5 ms de cálculo por petición:

| Escenario | Tiempo | Pet/s | CPU gastada | Hilos del pool |
|---|---|---|---|---|
| E/S con `await Task.Delay` | 118 ms | 1.693 | 73 ms | 4 → 9 |
| E/S con `Thread.Sleep` (bloqueando) | 2.126 ms | 94 | 527 ms | 9 → 28 |
| CPU síncrona | 132 ms | 1.513 | 872 ms | 28 → 28 |
| CPU envuelta en `await Task.Run` | 132 ms | 1.514 | 934 ms | 28 → 28 |

- **E/S**: la versión asíncrona termina en lo que dura la espera, con unos pocos hilos. La bloqueante es **18 veces más lenta** mientras el pool crea hilos (lección 19). También gasta **7 veces más CPU**, no menos: crear hilos y cambiar entre ellos también es trabajo.
- **CPU**: aquí la CPU es el límite (200 × 5 ms repartidos entre 8 núcleos ≈ 125 ms). Async no la hace más rápida, y `Task.Run` dentro de un servidor solo añade un salto de hilo y algo más de CPU.

| Dónde | Qué muestra |
|---|---|
| [InstantaneaProceso.cs](src/AutoShop.Api/Diagnostico/InstantaneaProceso.cs) | Foto del proceso: CPU acumulada, hilos del proceso y del pool, memoria y recolecciones. `PorcentajeCpuDesde` da el porcentaje como lo muestra `top`. |
| `GET /diagnostico/proceso` | La misma foto desde la API, junto a `/diagnostico/threadpool` (lección 19) |
| [Avanzado24CpuSincronoAsincrono.cs](src/AutoShop.App/Lecciones/Avanzado/Avanzado24CpuSincronoAsincrono.cs) | La carga y la tabla de arriba |
| [CpuSincronoAsincronoTests.cs](tests/AutoShop.Tests/Avanzado/CpuSincronoAsincronoTests.cs) | Esperar no gasta CPU y calcular sí. Esta colección se ejecuta sin paralelismo, porque la CPU es del proceso entero y la de otros tests se colaría en la medida. |

Matices respecto al artículo:
- Async no hace más rápido el código: hace que el servidor no se quede sin hilos mientras espera. Si la CPU está de verdad al 100 %, el problema es otro (el algoritmo, la serialización...) y async no lo arregla.
- `Task.Run` tiene sentido para sacar trabajo del hilo de una interfaz gráfica. En ASP.NET Core no hay hilo de interfaz que liberar.
- Esto cierra el recorrido de la asincronía: lección 7 (async/await), 19 (el pool), 22 (`ValueTask`), 23 (`Channels`) y 24 (la CPU).

| Regla | Error |
|---|---|
| `Task.Run(...)` sin `await`: nadie espera ni su resultado ni sus errores | CS4014 |
| Bloquear o envolver en `Task.Run` | Ninguno: compila, y por eso hay que medir |

---

## Asistencia de desarrollo

Codex contribuye a la implementación y documentación de las lecciones; la dirección del proyecto y la revisión de los cambios corresponden al autor del repositorio. Los commits hechos desde Codex se atribuyen a la cuenta de bot del conector de GitHub.
