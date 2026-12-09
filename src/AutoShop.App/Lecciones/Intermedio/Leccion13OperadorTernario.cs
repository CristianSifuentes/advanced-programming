using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 13 del curso · Operador ternario (operador condicional ?:)
// https://www.netmentor.es/entrada/operador-ternario
//
//     resultado = condición ? valorSiTrue : valorSiFalse;
//
// Corrección importante al artículo: el ternario NO "devuelve siempre un booleano".
// La CONDICIÓN es un bool; el RESULTADO es del tipo de las dos ramas (string, decimal, Vehiculo...).
// ============================================================================
public static class Leccion13OperadorTernario
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 13 · Operador ternario ===");

        Paso1DeIfATernario();
        Paso2Anidados();
        Paso3TipoDelResultado();
        Paso4SoloSeEvaluaUnaRama();
        Paso5ThrowYRef();
    }

    // Paso 1: el ejemplo del artículo aplicado al proyecto.
    private static void Paso1DeIfATernario()
    {
        Console.WriteLine("\n--- Paso 1: de if/else a ternario ---");
        Moto moto = new("Yamaha", "R7", 215m, 2, 73m, "Gasolina", 689);
        moto.Evaluar(aprobado: false, "Pastillas de freno gastadas");

        // Con if/else: 7 líneas para elegir un texto.
        string estadoIf;
        if (moto.EstaAprobado)
        {
            estadoIf = "apta para circular";
        }
        else
        {
            estadoIf = "debe volver al taller";
        }

        // Con ternario: una EXPRESIÓN, que se puede usar directamente donde va un valor.
        string estado = moto.EstaAprobado ? "apta para circular" : "debe volver al taller";
        Console.WriteLine($"{moto.Marca} {moto.Modelo}: {estado} (iguales: {estado == estadoIf})");

        // Ya se usa en el proyecto: Camion.Acelerar() y Moto.EstadoEvaluacion().
        // Regla práctica: ternario para ELEGIR UN VALOR; if para EJECUTAR ACCIONES distintas.
    }

    // Paso 2: ternarios anidados. Moto.PermisoNecesario frente a un switch con patrones.
    private static void Paso2Anidados()
    {
        Console.WriteLine("\n--- Paso 2: ternarios anidados ---");
        Moto[] motos =
        [
            new("Piaggio", "Zip", 45m, 2, 4m, "Gasolina", 50),
            new("Honda", "CB125R", 100m, 2, 14m, "Gasolina", 125),
            new("Kawasaki", "Z650", 190m, 2, 68m, "Gasolina", 649),
            new("BMW", "S1000RR", 300m, 2, 210m, "Gasolina", 999),
        ];

        foreach (Moto m in motos)
        {
            string conSwitch = PermisoConSwitch(m);
            Console.WriteLine($"{m.Marca,-9} {m.Cilindrada,4} cc {m.PotenciaKw,6} kW → {m.PermisoNecesario,-2} (switch: {conSwitch})");
        }

        // El ORDEN importa: gana la primera condición true. El artículo lo muestra cambiando el orden
        // de "mayor de edad" y "conducir": con el orden cambiado, "puede conducir" no sale nunca.
        Moto honda = motos[1];
        string malOrdenado = honda.PotenciaKw <= 35m ? "A2" : honda.Cilindrada <= 125 && honda.PotenciaKw <= 11m ? "A1" : "A";
        Console.WriteLine($"Honda con las condiciones en otro orden → {malOrdenado} (debería ser A1)");
    }

    // La alternativa moderna (C# 8+): expresión switch con patrones de propiedades y relacionales.
    // Mismo resultado; con muchos casos se lee mejor, y el compilador avisa si falta alguno (CS8509).
    private static string PermisoConSwitch(Moto m) => m switch
    {
        { Cilindrada: <= 50 } => "AM",
        { Cilindrada: <= 125, PotenciaKw: <= 11m } => "A1",
        { PotenciaKw: <= 35m } => "A2",
        _ => "A",
    };

    // Paso 3: ¿de qué tipo es el resultado? Las dos ramas tienen que encajar.
    private static void Paso3TipoDelResultado()
    {
        Console.WriteLine("\n--- Paso 3: el tipo del resultado ---");
        Coche coche = new("Mazda", "MX-5", 215m, 4, 184m, "Gasolina", "Trasera");
        Moto moto = new("Triumph", "Trident", 220m, 2, 81m, "Gasolina", 660);
        bool prefiereDosRuedas = true;

        // a) Tipo "natural": una rama se convierte a la otra (int → decimal). Aquí 'var' es decimal.
        #pragma warning disable IDE0008 // Avanzado 20: la lección enseña qué tipo infiere var
        var potencia = prefiereDosRuedas ? 81 : 184.5m;
        #pragma warning restore IDE0008
        Console.WriteLine($"var con int y decimal → {potencia.GetType().Name}");

        // b) Coche y Moto no se convierten una en otra: no hay tipo natural.
        //    var elegido = prefiereDosRuedas ? moto : coche;          // ❌ CS0173
        //    Desde C# 9 el ternario toma el tipo del DESTINO si lo escribes ("target-typed"):
        Vehiculo elegido = prefiereDosRuedas ? moto : coche;
        IInspeccionable inspeccionable = prefiereDosRuedas ? moto : coche;
        Console.WriteLine($"Vehiculo elegido: {elegido.Marca} · IInspeccionable: {inspeccionable.GetType().Name}");

        // c) Con null pasa lo mismo: null no tiene tipo, el destino se lo da.
        int? cilindrada = elegido is Moto m ? m.Cilindrada : null;
        Console.WriteLine($"Cilindrada: {cilindrada?.ToString() ?? "no aplica"}");
    }

    // Paso 4: solo se evalúa la rama elegida (como en un if).
    private static void Paso4SoloSeEvaluaUnaRama()
    {
        Console.WriteLine("\n--- Paso 4: solo se evalúa una rama ---");
        Camion camion = new("Iveco", "S-Way", 110m, 490m, "Diésel", 20000m, 3);

        // Si la condición es true, la rama de la derecha NO se ejecuta: no hay división por cero.
        decimal kilos = 0m;
        decimal porcentaje = kilos == 0 ? 0 : camion.CargaActual / kilos * 100;
        Console.WriteLine($"Porcentaje con 0 kg: {porcentaje} (sin DivideByZeroException)");

        string texto = camion.TryCargar(5000m) ? Avisar("cargado") : Avisar("rechazado");
        Console.WriteLine($"Resultado: {texto}");   // solo se ha impreso UN aviso

        static string Avisar(string que)
        {
            Console.WriteLine($"  (se evalúa la rama '{que}')");
            return que;
        }
    }

    // Paso 5: dos usos menos conocidos.
    private static void Paso5ThrowYRef()
    {
        Console.WriteLine("\n--- Paso 5: throw en una rama y ternario ref ---");

        // a) Expresión throw (C# 7): una rama puede lanzar. Útil para validar al asignar.
        string? marcaEntrada = "Volvo";
        string marca = marcaEntrada is { Length: > 0 } ? marcaEntrada : throw new ArgumentException("Marca vacía");
        Console.WriteLine($"Marca validada: {marca}");

        // b) Ternario 'ref' (C# 7.2): elige a QUÉ VARIABLE apuntar, no qué valor copiar.
        decimal depositoIzquierdo = 120m, depositoDerecho = 80m;
        ref decimal masVacio = ref depositoIzquierdo < depositoDerecho ? ref depositoIzquierdo : ref depositoDerecho;
        masVacio += 50m;   // modifica la variable original elegida
        Console.WriteLine($"Repostar el más vacío → izquierdo {depositoIzquierdo}, derecho {depositoDerecho}");
    }
}

// ============================================================================
// Laboratorio de errores (lección 13)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0173: sin tipo natural ni tipo de destino ---
// internal static class LabTernario1
// {
//     public static void Probar(bool b, Moto moto, Coche coche) { var v = b ? moto : coche; }
// }
// Solución: escribir el tipo destino (Vehiculo v = ...) o convertir una rama: b ? (Vehiculo)moto : coche

// --- 2 · CS0173: tampoco con null en las dos ramas: 'var' no sabe qué tipo darle ---
// internal static class LabTernario2
// {
//     public static void Probar(bool b) { var cc = b ? null : null; }
// }

// --- 3 · CS0029: precedencia. '+' se aplica ANTES que '?:' ---
// internal static class LabTernario3
// {
//     public static string Probar(Moto moto) => "Estado: " + moto.EstaAprobado ? "apta" : "no apta";
// }
// Por qué: se lee como ("Estado: " + moto.EstaAprobado) ? ... y un string no es una condición.
// Solución: "Estado: " + (moto.EstaAprobado ? "apta" : "no apta")

// --- 4 · CS8361 (+ errores de sintaxis en cascada): dentro de una interpolación, ':' empieza el formato ---
// internal static class LabTernario4
// {
//     public static string Probar(Moto moto) => $"Estado: {moto.EstaAprobado ? "apta" : "no apta"}";
// }
// Solución: paréntesis →  $"Estado: {(moto.EstaAprobado ? "apta" : "no apta")}"

// --- 5 · CS0201: un ternario no es una instrucción por sí solo ---
// internal static class LabTernario5
// {
//     public static void Probar(Moto moto) { (moto.EstaAprobado ? "apta" : "no apta"); }
// }
// Por qué: ?: produce un VALOR y hay que usarlo (asignarlo, devolverlo, pasarlo). Para elegir ACCIONES, usa if.

// --- 6 · CS8209: tampoco sirve para elegir entre dos métodos void ---
// internal static class LabTernario6
// {
//     public static void Probar(Moto moto) { _ = moto.EstaAprobado ? moto.Arrancar() : moto.Apagar(); }
// }
// Por qué: void no es un valor que se pueda asignar (ni siquiera al descarte _).
