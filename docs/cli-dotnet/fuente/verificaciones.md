# Registro de verificaciones

Cada línea marcada `- [x]` es una afirmación de los PDF que se ejecutó de verdad en esta máquina
(macOS osx-arm64, SDK 11.0.100 y 10.0.403, runtimes 11.0.0 y 10.0.14), diciembre de 2026.
`generar_pdf.sh` cuenta las líneas `- [x]` y pone el número en el cierre de cada PDF.

## Controlador y entorno
- [x] `dotnet --version` → 11.0.100 sin global.json (gana el SDK más reciente)
- [x] `dotnet --info` muestra RID osx-arm64 y Base Path del SDK 11.0.100
- [x] `dotnet --list-sdks` → 10.0.403 y 11.0.100
- [x] `dotnet --list-runtimes` → Microsoft.NETCore.App 10.0.14 y 11.0.0
- [x] `dotnet --list-sdks --arch arm64` funciona con el SDK 10
- [x] `dotnet sdk check` → 10.0.403 tiene parche 10.0.404; 11.0.100 al día
- [x] `dotnet new globaljson --sdk-version 11.0.100 --roll-forward latestFeature` → { "sdk": { "rollForward": "latestFeature", "version": "11.0.100" } }
- [x] global.json con version 10.0.403 y rollForward disable hace que `dotnet --version` dé 10.0.403
- [x] `DOTNET_CLI_UI_LANGUAGE=en` cambia la salida de la CLI a inglés
- [x] `DOTNET_CLI_TELEMETRY_OPTOUT` no está definida en esta máquina (telemetría activa)
- [x] `dotnet completions script zsh` genera un script con compdef
- [x] `eval "$(dotnet completions script zsh)"` tras compinit define la función _dotnet

## Ejecutar una app
- [x] `dotnet cuerpo.dll` arranca la App con el runtime 11.0.0
- [x] `dotnet exec --runtimeconfig … --depsfile … cuerpo.dll` arranca igual
- [x] `dotnet --roll-forward LatestPatch pub/App.dll` funciona
- [x] `dotnet --roll-forward Disable cuerpo.dll` funciona (11.0.0 exacto instalado)
- [x] `dotnet --fx-version 10.0.14 cuerpo.dll` falla: FileNotFoundException System.Runtime 11.0.0.0 (exit 134)
- [x] `dotnet --fx-version 11.0.5 cuerpo.dll` falla: «You must install or update .NET»
- [x] cuerpo.runtimeconfig.json pide Microsoft.NETCore.App 11.0.0 y System.Globalization.Invariant true

## dotnet new
- [x] `dotnet new list` → 58 plantillas; `--ignore-constraints` → 64
- [x] `dotnet new list --type project|item|solution` → 33 / 20 / 3 (las de solución son de Aspire)
- [x] `dotnet new list --tag Test` → xunit, nunit, mstest y variantes
- [x] `dotnet new list console --language "F#"` → console admite C#, F#, VB
- [x] `dotnet new list xunit --columns author,type` falla: «Argumento 'author,type' no reconocido»
- [x] `dotnet new list xunit --columns author --columns type` funciona
- [x] `dotnet new search spa` consulta NuGet.org (websharper-spa 261k descargas)
- [x] `dotnet new search` sin nombre ni filtro: «no se especificó suficiente información»
- [x] `dotnet new search --type solution` ≈ 926 resultados
- [x] `dotnet new details NUnit3.DotNetNew.Template` → versión 1.9.0, plantillas nunit y nunit-test
- [x] `dotnet new details` de un paquete inexistente → exit 103
- [x] `dotnet new install ./carpeta` instala una plantilla local
- [x] reinstalar la misma plantilla → exit 106 y sugiere --force
- [x] `dotnet new uninstall <ruta>` la desinstala
- [x] `dotnet new uninstall` sin argumentos lista Aspire.ProjectTemplates 13.6.5
- [x] `dotnet new update --check-only` (= --dry-run) → Aspire 13.6.5 → 17.0.1
- [x] `dotnet new install --prerelease` existe en el SDK 11 y no en el 10
- [x] `dotnet new sln -n MiTienda` crea MiTienda.slnx (SDK 11 y SDK 10)
- [x] `dotnet new sln --format sln` crea .sln
- [x] `dotnet new sln … --no-restore` → exit 127 (opción no válida en una solución)
- [x] `dotnet new console` → net11.0; `-f net10.0` → net10.0
- [x] `dotnet new console --use-program-main` → class Program con static void Main
- [x] `dotnet new console --langVersion 12` → <LangVersion>12
- [x] `dotnet new classlib` y `dotnet new xunit` crean proyectos que compilan
- [x] la plantilla xunit trae xunit 2.9.3, runner 3.1.5, Test.Sdk 17.14.1, coverlet 6.0.4
- [x] `dotnet new webapi` crea una API mínima; `--use-controllers` añade Controllers/
- [x] `dotnet new mstest --test-runner MSTest` falla (exit 127); valores: Microsoft.Testing.Platform | VSTest
- [x] `dotnet new mstest --test-runner Microsoft.Testing.Platform` → EnableMSTestRunner + OutputType Exe
- [x] `dotnet new mstest --sdk` → <Project Sdk="MSTest.Sdk/4.2.3">
- [x] `dotnet new buildprops --inherit --use-artifacts` → Import del props superior + ArtifactsPath
- [x] `dotnet new editorconfig` → 389 líneas; `--empty` → 2
- [x] `dotnet new globaljson --test-runner` existe
- [x] `dotnet new editorconfig --dry-run` → «Se habrían tomado acciones de archivo: Crear: ./.editorconfig»
- [x] `dotnet new tool-manifest` crea dotnet-tools.json en la carpeta actual (SDK 11)
- [x] angular, react y blazorserver ya no están instaladas

## Compilar, ejecutar, probar
- [x] `dotnet restore` explícito funciona
- [x] `dotnet restore --use-lock-file` crea packages.lock.json
- [x] `dotnet build` deja App.dll, App, App.pdb, App.deps.json, App.runtimeconfig.json y Dominio.dll en bin/Debug/net11.0
- [x] `dotnet build -c Release`
- [x] `dotnet build -p:Version=1.2.3.4` → la versión queda como 1.2.3.4+<sha de git>
- [x] `dotnet build -bl:build.binlog` → ≈ 550 KB para 3 proyectos
- [x] `dotnet build --artifacts-path ./artifacts` → artifacts/obj|bin/<Proyecto>/debug
- [x] `dotnet build -t:Clean`
- [x] `dotnet build --no-restore` tras un restore
- [x] `dotnet build -v q`
- [x] carpeta con dos .csproj → MSB1011
- [x] `dotnet run --project src/App`
- [x] `dotnet run --project src/App -- hola mundo` pasa los argumentos a la app
- [x] `dotnet run --project src/App -e MODO=campo` → la app lee MODO=campo
- [x] `dotnet watch --project src/App` → «Hot reload enabled» y «Press Ctrl+R to restart»
- [x] `dotnet test` ejecuta las pruebas
- [x] `dotnet test --no-build`
- [x] `dotnet test --list-tests` lista Crece y Florece
- [x] `dotnet test --filter "FullyQualifiedName~Crece"` ejecuta 1 prueba
- [x] `dotnet test --logger trx --results-directory ./resultados` crea un .trx
- [x] `dotnet clean` → bin de 8 a 0 archivos, obj de 27 a 15; conserva project.assets.json
- [x] `dotnet clean -c Release`
- [x] `dotnet publish src/App -c Release -o ./pub` → App, App.dll, App.deps.json, App.runtimeconfig.json, Dominio.dll…
- [x] `dotnet publish` sin -c publica en bin/Release/<tfm>/publish
- [x] `dotnet publish -r osx-arm64 --self-contained -p:PublishSingleFile=true` → un ejecutable App de 84 MB que arranca
- [x] `dotnet pub/App.dll` → Hello, World!
- [x] `dotnet pack src/Dominio -c Release -o ./nupkg` → Dominio.1.0.0.nupkg
- [x] `dotnet pack /p:PackageVersion=3.0.0` → Dominio.3.0.0.nupkg
- [x] `dotnet pack --no-build --output nupkgs`

## Apps de un solo archivo
- [x] `dotnet run hola.cs`, `dotnet build hola.cs` y `dotnet clean hola.cs`
- [x] `dotnet app.cs` (sin run) ejecuta la app
- [x] `#!/usr/bin/env -S dotnet --` + chmod +x → `./app.cs Cristian` funciona
- [x] `#:property LangVersion=preview` aplica la propiedad
- [x] `#:include util.cs` incluye otro archivo (también en el SDK 10)
- [x] `dotnet project convert app.cs -o conv` → app.csproj con LangVersion preview y util.cs copiado
- [x] `dotnet project convert hola.cs` → hola/hola.csproj + hola/hola.cs
- [x] `dotnet clean file-based-apps` existe («Removes artifacts created for file-based apps»)
- [x] `dotnet reference add --file` existe en el SDK 10

## Solución, referencias y paquetes
- [x] `dotnet sln add src/App src/Dominio tests/Tests` y `dotnet sln list`
- [x] `dotnet sln remove`
- [x] `dotnet sln X.slnx add **/*.csproj` añade TODOS los .csproj del árbol, también los sueltos
- [x] `dotnet sln Antiguo.sln migrate` crea Antiguo.slnx
- [x] `dotnet reference add src/Dominio --project src/App` y `dotnet reference list --project src/App`
- [x] `dotnet reference remove src/Dominio --project tests/Tests`
- [x] la forma antigua `dotnet add src/App reference src/Dominio` sigue funcionando en el SDK 11
- [x] la forma antigua `dotnet remove src/App reference src/Dominio` sigue funcionando
- [x] `dotnet list src/App reference` y `dotnet list src/App package` siguen funcionando
- [x] `dotnet reference list` funciona con el SDK 10
- [x] `dotnet package add Humanizer.Core --project src/Dominio`
- [x] `dotnet package list --project src/Dominio` (y `--outdated`)
- [x] `dotnet package remove Humanizer.Core --project src/Dominio`
- [x] `dotnet package search Humanizer --take 3`
- [x] `dotnet nuget why src/App/App.csproj Humanizer.Core` explica la dependencia transitiva
- [x] `dotnet nuget locals all --list`
- [x] `dotnet nuget list source`
- [x] `dotnet nuget config paths`

## Herramientas, cargas y mantenimiento
- [x] `dotnet tool list -g` y `dotnet tool list --local`
- [x] `dotnet tool search dotnet-ef --take 2`
- [x] `dnx` existe en /usr/local/share/dotnet/dnx y `dnx --help` funciona
- [x] `dotnet tool exec --help` → «Executes a tool from source without permanently installing it»
- [x] `dotnet workload list` y `dotnet workload --info`
- [x] `dotnet build-server shutdown`
- [x] `dotnet dev-certs https --check` → certificado válido hasta 2027-11-08
- [x] `dotnet format --verify-no-changes` → EukaryoticCell exit 0; AutoShop exit 2 con 13 WHITESPACE
- [x] `dotnet format whitespace --verify-no-changes`
- [x] `dotnet format --framework` existe en el SDK 11 y no en el 10
- [x] `dotnet msbuild -getProperty:AssemblyName` → JSON con "cuerpo"
- [x] `dotnet msbuild -preprocess:pp.xml` → 13 369 líneas con el import de Directory.Build.props
- [x] `dotnet watch --help`, `dotnet build --help`
- [x] la ayuda de `dotnet build` no lista -bl, -p ni --tl, pero funcionan (pasan a MSBuild)
