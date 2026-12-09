using AutoShop.Store;
using AutoShop.Store.Presupuestos;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 20 · var o tipo concreto
// https://www.netmentor.es/entrada/var-vs-tipo-concreto
//
// 'var' no es 'dynamic' ni 'object': el compilador pone el tipo de la expresión de la derecha y la variable queda
// tipada igual que si se escribiera. La discusión es de LECTURA y de MANTENIMIENTO, no de rendimiento (el IL es el
// mismo). Este proyecto eligió tipo explícito a la izquierda y new() a la derecha, y lo dejó escrito:
//   .editorconfig                  IDE0008 (usa tipo explícito) e IDE0090 (usa new()) como avisos
//   Directory.Build.props          EnforceCodeStyleInBuild: los avisos de estilo salen al compilar → con
//                                  TreatWarningsAsErrors, un 'var' fuera de sitio no compila
//   lecciones que enseñan qué infiere var (3, 13, 14, 21, 33 intermedio): #pragma con el motivo, línea a línea
//   este archivo                   excepción en .editorconfig (es la lección sobre var)
//
// Matices respecto al artículo:
//   - Lo que importa es que haya UNA convención y que la compruebe la máquina. Las dos opciones se defienden; la
//     mezcla, no. Muchos equipos usan var "cuando el tipo es evidente": también se puede expresar en .editorconfig.
//   - El argumento más fuerte a favor del tipo explícito no es leer: es que un CAMBIO de tipo (por ejemplo, un
//     método que pasa a ser async) rompe la compilación en el sitio que importa, en vez de cambiar en silencio lo
//     que hace el código (paso 3).
//   - var siempre declara la variable como anulable (string?): el análisis de nulos sigue el valor, pero la
//     variable acepta null sin aviso (paso 4).
// ============================================================================
public static class Avanzado20Var
{
    public static Task EjecutarAsync()
    {
        Paso1VarEsTipadoEstatico();
        Paso2ElTipoExplicitoComoContrato();
        Paso3UnCambioDeTipoSilencioso();
        Paso4VarYLosNulos();
        return Task.CompletedTask;
    }

    private static RepositorioVehiculosEnMemoria Repositorio()
    {
        RepositorioVehiculosEnMemoria repositorio = new();
        repositorio.Registrar("1234 BCD", new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));
        return repositorio;
    }

    private static void Paso1VarEsTipadoEstatico()
    {
        Console.WriteLine("\n--- Paso 1: var toma el tipo ESTÁTICO de la expresión ---");
        var vehiculo = Repositorio().Buscar("1234 BCD");
        // El objeto es un Coche, pero la variable es lo que devuelve Buscar: VehiculoMotorizado?.
        // vehiculo.Traccion no compila (CS1061), igual que con el tipo escrito.
        Console.WriteLine($"Tipo de la variable: {TipoEstatico(vehiculo)} · tipo del objeto: {vehiculo?.GetType().Name}");

        var horas = 7 / 2;   // int / int → int: 3, no 3,5. Escribir 'decimal horas = 7 / 2;' tampoco lo arregla
        Console.WriteLine($"var horas = 7 / 2 → {horas} ({TipoEstatico(horas)}): el tipo lo decide la DERECHA");
    }

    private static string TipoEstatico<T>(T _) => Nombre(typeof(T));

    private static string Nombre(Type tipo) => tipo.IsGenericType
        ? $"{tipo.Name[..tipo.Name.IndexOf('`', StringComparison.Ordinal)]}<{string.Join(", ", tipo.GetGenericArguments().Select(Nombre))}>"
        : tipo.Name;

    private static void Paso2ElTipoExplicitoComoContrato()
    {
        Console.WriteLine("\n--- Paso 2: el tipo explícito dice qué se PUEDE hacer con la variable ---");
        var lineas = new List<LineaPresupuesto> { new("Frenos", 82.5m) };
        IReadOnlyList<LineaPresupuesto> soloLectura = lineas;
        // lineas.Add(...) compila; soloLectura.Add(...) no (CS1061). Con var la variable es List<T>, con todo su API:
        // el tipo explícito con una interfaz expresa "aquí solo se lee".
        Console.WriteLine($"var → {TipoEstatico(lineas)} · explícito → {TipoEstatico(soloLectura)}");
        Console.WriteLine($"Sobrecarga elegida con var: {Describir(lineas)} · con el tipo explícito: {Describir(soloLectura)}");
    }

    private static string Describir(List<LineaPresupuesto> _) => "Describir(List<T>)";

    private static string Describir(IReadOnlyList<LineaPresupuesto> _) => "Describir(IReadOnlyList<T>)";

    private static void Paso3UnCambioDeTipoSilencioso()
    {
        Console.WriteLine("\n--- Paso 3: el método pasa a ser async y alguien olvida el await ---");
        RepositorioVehiculosEnMemoria repositorio = Repositorio();

        // Versión 1: Buscar es síncrono.
        var antes = repositorio.Buscar("0000 XXX");
        Console.WriteLine($"Antes (Buscar):       {(antes is null ? "no existe" : "existe")}");

        // Versión 2: se cambia a BuscarAsync... y la línea sigue compilando con var: ahora 'despues' es un Task,
        // que NUNCA es null. El código dice "existe" para una matrícula que no existe.
        var despues = repositorio.BuscarAsync("0000 XXX");
        Console.WriteLine($"Después (BuscarAsync): {(despues is null ? "no existe" : "existe")}   ← ❌ {TipoEstatico(despues)}");

        // Con el tipo explícito, el mismo cambio NO compila (CS0029) justo en esta línea:
        //   VehiculoMotorizado? despues = repositorio.BuscarAsync("0000 XXX");
        Console.WriteLine("Con 'VehiculoMotorizado? despues = ...' el olvido del await es un error de compilación (CS0029).");
    }

    private static void Paso4VarYLosNulos()
    {
        Console.WriteLine("\n--- Paso 4: var declara la variable como anulable ---");
        var matricula = "1234 BCD";
        matricula = null;   // sin aviso: var es string?. Con 'string matricula' sería CS8600 (aquí, error)
        Console.WriteLine($"var matricula = \"1234 BCD\"; matricula = null; → compila sin aviso (es {(matricula is null ? "null" : matricula)})");
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 20)
// ============================================================================

// --- 1 · CS0815: var necesita un valor del que sacar el tipo; null no tiene tipo ---
// var cliente = null;

// --- 2 · CS0818: var sin inicializar ---
// var cliente;

// --- 3 · CS0820: un inicializador de array sin tipo (con tipo: int[] horas = { 1, 2 }; o con var: new[] { 1, 2 }) ---
// var horas = { 1, 2 };

// --- 4 · CS0266: var total = 0 es int; sumarle un decimal no compila ---
// var total = 0; total += presupuesto.Total;

// --- 5 · CS0029: el tipo explícito detecta el await olvidado (paso 3) ---
// VehiculoMotorizado? vehiculo = repositorio.BuscarAsync("1234 BCD");

// --- 6 · CS8600: con el tipo explícito no anulable, asignar null avisa (y aquí es error) ---
// string matricula = "1234 BCD"; matricula = null;

// --- 7 · IDE0008: la convención del proyecto (fuera de este archivo) ---
// var matricula = Matricula.Parse("1234 BCD");
