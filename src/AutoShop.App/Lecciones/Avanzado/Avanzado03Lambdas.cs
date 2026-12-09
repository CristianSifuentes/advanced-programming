using System.Linq.Expressions;
using AutoShop.Store;
using AutoShop.Store.Busqueda;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 03 · Expresiones lambda
// https://www.netmentor.es/entrada/lambda-expressions-csharp
//
// Una lambda es un método sin nombre escrito donde se usa: (parámetros) => cuerpo.
// No tiene tipo por sí misma: se convierte en un DELEGADO (lección 1) o en un ÁRBOL DE EXPRESIÓN,
// según dónde se asigne.
//
// En el proyecto:
//   FiltroOfertas          condiciones como Expression<Func<Oferta, bool>>, combinadas y compiladas una vez
//   Catalogo.Buscar        recibe el filtro
//   ReglasInspeccion       lambdas 'static' dentro de las reglas
//
// Matices respecto al artículo:
//   - Las lambdas no son "una forma corta de LINQ": LINQ las usa, pero son anteriores e independientes.
//   - Una lambda que usa una variable de fuera la CAPTURA (closure): lee su valor al EJECUTARSE, no al crearse.
//   - Desde C# 10 tienen "tipo natural" (var f = (int x) => x * 2; es Func<int, int>) y desde C# 12
//     admiten parámetros con valor por defecto.
// ============================================================================
public static class Avanzado03Lambdas
{
    public static Task EjecutarAsync()
    {
        Paso1Sintaxis();
        Paso2Closures();
        Paso3LambdasEstaticas();
        Paso4DelegadoFrenteAArbol();
        Paso5BuscarEnElCatalogo();
        return Task.CompletedTask;
    }

    private static void Paso1Sintaxis()
    {
        Console.WriteLine("\n--- Paso 1: formas de escribir una lambda ---");
        Func<decimal, decimal> conIva = precio => precio * 1.21m;                 // de expresión
        Func<decimal, decimal, decimal> descuento = (precio, porcentaje) =>       // de bloque: con { } y return
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(porcentaje, 1m);
            return precio * (1 - porcentaje);
        };
        Action saludo = () => Console.WriteLine("  sin parámetros: ()");
        Func<int, int, int> soloElPrimero = (a, _) => a;                          // descarte: el parámetro no se usa

        #pragma warning disable IDE0008 // Avanzado 20: la lección enseña el tipo natural que infiere var
        var mitad = (decimal x) => x / 2;                                         // tipo natural: Func<decimal, decimal>
        #pragma warning restore IDE0008
        var horas = (decimal tarifa, int horasTrabajo = 1) => tarifa * horasTrabajo;   // C# 12: valor por defecto

        saludo();
        Console.WriteLine($"conIva(100) = {conIva(100m)} · descuento(100, 0.1) = {descuento(100m, 0.1m)} · soloElPrimero(1, 2) = {soloElPrimero(1, 2)}");
        Console.WriteLine($"var mitad → {mitad.GetType().Name} · mitad(9) = {mitad(9m)} · horas(45) = {horas(45m)} (tipo {horas.GetType().Name}: delegado anónimo generado)");
    }

    // Paso 2: la lambda captura la VARIABLE, no su valor en ese momento.
    private static void Paso2Closures()
    {
        Console.WriteLine("\n--- Paso 2: closures ---");
        decimal tarifa = 40m;
        Func<decimal, decimal> manoDeObra = horas => horas * tarifa;
        tarifa = 55m;   // cambia DESPUÉS de crear la lambda
        Console.WriteLine($"manoDeObra(2) = {manoDeObra(2m)} (usa 55, el valor al ejecutar)");

        // Un contador "privado" que sobrevive entre llamadas: la variable vive en la display class, no en la pila.
        Func<int> siguienteTurno = CrearContador();
        Console.WriteLine($"Turnos: {siguienteTurno()}, {siguienteTurno()}, {siguienteTurno()}");

        // La trampa clásica del for: TODAS las lambdas comparten la MISMA variable i.
        List<Func<int>> conFor = [];
        for (int i = 0; i < 3; i++)
        {
            conFor.Add(() => i);
        }
        // En foreach no pasa desde C# 5: cada vuelta tiene su propia variable.
        List<Func<int>> conForeach = [];
        foreach (int i in Enumerable.Range(0, 3))
        {
            conForeach.Add(() => i);
        }
        Console.WriteLine($"for: {string.Join(", ", conFor.Select(f => f()))} · foreach: {string.Join(", ", conForeach.Select(f => f()))}");
    }

    private static Func<int> CrearContador()
    {
        int turno = 0;
        return () => ++turno;
    }

    // Paso 3: 'static' prohíbe capturar. Sirve para no reservar memoria sin darse cuenta.
    private static void Paso3LambdasEstaticas()
    {
        Console.WriteLine("\n--- Paso 3: lambdas static ---");
        Func<Neumatico, bool> gastado = static n => n.NecesitaCambio;
        Func<Neumatico, bool> otraVez = static n => n.NecesitaCambio;
        Console.WriteLine($"Misma lambda sin capturas creada dos veces en el mismo sitio: ReferenceEquals = {ReferenceEquals(Crear(), Crear())} (caché del compilador)");
        Console.WriteLine($"Dos lambdas iguales en sitios distintos: ReferenceEquals = {ReferenceEquals(gastado, otraVez)}");

        int umbral = 80;
        Console.WriteLine($"Con captura, cada llamada crea un delegado nuevo: {ReferenceEquals(ConCaptura(umbral), ConCaptura(umbral))}");

        static Func<Neumatico, bool> Crear() => static n => n.NecesitaCambio;
        static Func<Neumatico, bool> ConCaptura(int u) => n => n.DesgastePorcentaje >= u;
    }

    // Paso 4: la misma lambda como delegado o como árbol.
    private static void Paso4DelegadoFrenteAArbol()
    {
        Console.WriteLine("\n--- Paso 4: Func frente a Expression ---");
        Func<Oferta, bool> comoDelegado = o => o.Precio < 30_000m;
        Expression<Func<Oferta, bool>> comoArbol = o => o.Precio < 30_000m;

        Console.WriteLine($"Delegado: {comoDelegado.Method}  (solo se puede ejecutar)");
        Console.WriteLine($"Árbol:    {comoArbol}  · NodeType del cuerpo: {comoArbol.Body.NodeType}");
        BinaryExpression comparacion = (BinaryExpression)comoArbol.Body;
        Console.WriteLine($"  izquierda: {comparacion.Left} · derecha: {comparacion.Right}");
        Console.WriteLine($"  compilado y ejecutado: {comoArbol.Compile()(new Oferta(new Coche(), 25_000m))}");
    }

    private static void Paso5BuscarEnElCatalogo()
    {
        Console.WriteLine("\n--- Paso 5: FiltroOfertas en el catálogo ---");
        Catalogo catalogo = new();
        catalogo.Publicar(new Oferta(new Coche("BMW", "M3", 250m, 4, 480m, "Gasolina", "Trasera"), 89_000m));
        catalogo.Publicar(new Oferta(new Coche("BMW", "Serie 1", 220m, 4, 140m, "Diésel", "Trasera"), 32_000m));
        catalogo.Publicar(new Oferta(new Moto("BMW", "R 1250 GS", 220m, 2, 136m, "Gasolina", 1254), 21_000m));
        catalogo.Publicar(new Oferta(new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"), 27_000m));

        FiltroOfertas filtro = new FiltroOfertas()
            .DeMarca("bmw")
            .DelTipo<Coche>()
            .Donde(o => o.Vehiculo.PotenciaMotor >= 100m)
            .PrecioMaximo(50_000m);

        Console.WriteLine($"Filtro: {filtro}");
        Console.WriteLine($"Resultado: {string.Join(" | ", catalogo.Buscar(filtro))}");
        // En el texto del árbol, la marca aparece como value(...<>c__DisplayClass...).marca: es la variable capturada.
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 03)
// ============================================================================

// --- 1 · CS8820: una lambda static no puede capturar ---
// int umbral = 80;
// Func<Neumatico, bool> f = static n => n.DesgastePorcentaje >= umbral;

// --- 2 · CS8917: sin tipos en los parámetros no hay tipo natural ---
// var doble = x => x * 2;
// Solución: var doble = (int x) => x * 2;   o   Func<int, int> doble = x => x * 2;

// --- 3 · CS0834: una lambda de BLOQUE no se puede convertir en árbol de expresión ---
// Expression<Func<Oferta, bool>> e = o => { return o.Precio > 0; };

// --- 4 · CS1632: no se puede salir de la lambda con break / continue del bucle de fuera ---
// foreach (int i in Enumerable.Range(0, 3)) { Action a = () => { break; }; }
