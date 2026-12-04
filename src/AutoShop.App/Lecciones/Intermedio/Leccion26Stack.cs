using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 26 del curso · Stack<T> (pila)
// https://www.netmentor.es/entrada/tipo-stack
//
// LIFO: el último que entra es el primero que sale. Como una pila de platos.
//   Push(x)  pone arriba      Pop()  saca el de arriba      Peek()  mira el de arriba
// Todas O(1). TryPop / TryPeek sin excepción si está vacía.
//
// En el proyecto:
//   OrdenTrabajo   deshacer / rehacer con dos pilas (siempre se deshace lo más reciente)
//
// Matiz al artículo: el Stack no genérico (System.Collections.Stack) guarda object, así que cada int
// o struct se mete en una caja (boxing, lección 23) y hay que hacer cast al sacar. Siempre Stack<T>.
// ============================================================================
public static class Leccion26Stack
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 26 · Stack ===");

        Paso1DeshacerYRehacer();
        Paso2OrdenDeRecorrido();
        Paso3ColaOPila();
        Paso4LaPilaDeLlamadas();
    }

    // Paso 1: la orden de trabajo de un coche, con deshacer y rehacer.
    private static void Paso1DeshacerYRehacer()
    {
        Console.WriteLine("\n--- Paso 1: deshacer y rehacer (OrdenTrabajo) ---");
        OrdenTrabajo orden = new(new Coche("Peugeot", "308", 205m, 4, 130m, "Diésel", "Delantera"));

        orden.Agregar(new TareaTaller("Cambiar pastillas", 1.5m));
        orden.Agregar(new TareaTaller("Cambiar aceite", 0.5m));
        orden.Agregar(new TareaTaller("Alinear dirección", 1m));
        orden.Quitar("Cambiar pastillas");
        Mostrar("Tras 3 altas y 1 baja");
        Console.WriteLine($"  Historial (cima primero): {string.Join(" ← ", orden.Historial)}");
        Console.WriteLine($"  Peek → se desharía: {orden.SiguienteADeshacer}");

        orden.Deshacer();   // vuelve "Cambiar pastillas" A SU SITIO (la posición 0)
        orden.Deshacer();   // quita "Alinear dirección"
        Mostrar("Deshacer ×2");

        orden.Rehacer();
        Mostrar("Rehacer");

        orden.Agregar(new TareaTaller("Lavado", 0.25m));   // un cambio nuevo borra lo que quedaba por rehacer
        Console.WriteLine($"  Tras un cambio nuevo, ¿se puede rehacer? {orden.PuedeRehacer}");

        while (orden.Deshacer())
        {
        }
        Mostrar("Deshacer hasta vaciar la pila");

        void Mostrar(string paso) =>
            Console.WriteLine($"  {paso}: [{string.Join(", ", orden.Tareas.Select(t => t.Descripcion))}] · {orden.HorasTotales} h");
    }

    // Paso 2: el orden en que se ve una pila (y una trampa al copiarla).
    private static void Paso2OrdenDeRecorrido()
    {
        Console.WriteLine("\n--- Paso 2: orden de recorrido ---");
        Stack<string> marcas = new();
        marcas.Push("Audi");
        marcas.Push("Opel");
        marcas.Push("BMW");

        // foreach y ToArray van de la CIMA al fondo: el orden en que saldrían con Pop.
        Console.WriteLine($"foreach: {string.Join(", ", marcas)} · Peek: {marcas.Peek()}");

        // Trampa: el constructor que recibe una colección hace Push de cada elemento EN ORDEN.
        // Al recorrer la pila original (cima primero) y apilar, la copia queda AL REVÉS.
        Stack<string> copiaMal = new(marcas);
        Console.WriteLine($"new Stack<T>(pila):          cima = {copiaMal.Peek()} (¡invertida!)");
        Stack<string> copiaBien = new(marcas.Reverse());
        Console.WriteLine($"new Stack<T>(pila.Reverse()): cima = {copiaBien.Peek()}");

        // Vacía: Pop() lanza; TryPop() no.
        Stack<string> vacia = new();
        try
        {
            vacia.Pop();
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"Pop() vacía → InvalidOperationException: {ex.Message} · TryPop → {vacia.TryPop(out _)}");
        }
    }

    // Paso 3: elegir bien entre cola y pila. Un almacén de neumáticos.
    private static void Paso3ColaOPila()
    {
        Console.WriteLine("\n--- Paso 3: ¿cola o pila? Un almacén de neumáticos ---");
        // Los neumáticos envejecen aunque no se usen: hay que vender primero los más antiguos (FIFO).
        // Pero si se apilan uno encima de otro (una pila física), siempre se coge el de arriba: el más nuevo.
        string[] llegadas = ["lote enero", "lote febrero", "lote marzo", "lote abril"];

        Stack<string> pila = new(llegadas);
        Queue<string> estanteria = new(llegadas);
        Console.WriteLine($"Vender 2 desde una pila:       {pila.Pop()}, {pila.Pop()} → en el fondo se queda el '{pila.Last()}'");
        Console.WriteLine($"Vender 2 desde una estantería: {estanteria.Dequeue()}, {estanteria.Dequeue()} → rotación correcta");
        // La estructura de datos no es un detalle técnico: decide el comportamiento del negocio.
    }

    // Paso 4: "la pila" más famosa es la de llamadas (lección 23: el stack de memoria).
    private static void Paso4LaPilaDeLlamadas()
    {
        Console.WriteLine("\n--- Paso 4: la pila de llamadas, y recursión sin recursión ---");
        // Cada llamada a un método apila un "marco" (variables locales, dirección de retorno); al volver, se desapila.
        // Una recursión demasiado profunda la llena: StackOverflowException, que NO se puede capturar
        // y cierra el proceso. Una solución: cambiar la recursión por un Stack<T> propio, que vive en el heap.

        // Ejemplo: recorrer la jerarquía de clases de vehículos del proyecto (lecciones de herencia)
        // en profundidad, sin recursión.
        Type[] tipos = typeof(Vehiculo).Assembly.GetTypes();
        Stack<(Type Tipo, int Nivel)> pendientes = new();
        pendientes.Push((typeof(Vehiculo), 0));

        while (pendientes.TryPop(out (Type Tipo, int Nivel) actual))
        {
            Console.WriteLine($"  {new string(' ', actual.Nivel * 2)}{actual.Tipo.Name}{(actual.Tipo.IsAbstract ? " (abstract)" : actual.Tipo.IsSealed ? " (sealed)" : "")}");
            // Se apilan los hijos en orden inverso para que salgan en orden alfabético (LIFO).
            foreach (Type hijo in tipos.Where(t => t.BaseType == actual.Tipo).OrderByDescending(t => t.Name))
            {
                pendientes.Push((hijo, actual.Nivel + 1));
            }
        }
    }
}

// ============================================================================
// Laboratorio de errores (lección 26)
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// ============================================================================

// --- 1 · CS0021: una pila no tiene indexador ---
// internal static class LabStack1
// {
//     public static string Probar(Stack<string> pila) => pila[0];
// }

// --- 2 · CS7036: Push necesita el elemento ---
// internal static class LabStack2
// {
//     public static void Probar(Stack<string> pila) => pila.Push();
// }

// --- 3 · CS0266: el Stack no genérico devuelve object (hace falta cast) ---
// internal static class LabStack3
// {
//     public static int Probar()
//     {
//         System.Collections.Stack pila = new();
//         pila.Push(5);          // boxing: el 5 va a una caja en el heap
//         int cinco = pila.Pop();
//         return cinco;
//     }
// }
// Solución: Stack<int> (sin cajas ni casts).

// --- 4 · CS1061: el historial de OrdenTrabajo es privado (solo se toca con Agregar/Quitar/Deshacer) ---
// (Desde otro ensamblado un miembro private ni se ve: CS1061, no CS0122. Lo vimos en la lección 3.)
// internal static class LabStack4
// {
//     public static void Probar(OrdenTrabajo orden) => orden._deshacer.Clear();
// }
