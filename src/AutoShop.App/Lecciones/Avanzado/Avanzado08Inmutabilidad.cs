using System.Collections.Immutable;
using AutoShop.Store;
using AutoShop.Store.Presupuestos;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 08 · Inmutabilidad del código
// https://www.netmentor.es/entrada/inmutabilidad-csharp
//
// Un objeto inmutable no cambia después de crearse. Para "cambiarlo" se crea otro.
//
// En el proyecto:
//   Presupuesto            record con init, ImmutableList y validación en el init (también en cada 'with')
//   OrdenTrabajo           mutable (se edita y se deshace) y produce una FOTO inmutable: Presupuestar()
//   TarifasTaller          FrozenDictionary: datos fijos optimizados para leer
//   InformeInspeccion      copia defensiva de los defectos: un record no es inmutable "en profundidad"
//   Matricula, Neumatico   (curso intermedio) readonly record struct
//
// Matices respecto al artículo:
//   - readonly / init / record dan inmutabilidad SUPERFICIAL: la referencia no cambia, pero el objeto al que apunta
//     puede ser mutable (una List dentro de un record). Para inmutabilidad completa, todo lo de dentro debe serlo.
//   - IReadOnlyList / AsReadOnly no es inmutable: es una vista que impide escribir a QUIEN LA RECIBE, no al dueño.
// ============================================================================
public static class Avanzado08Inmutabilidad
{
    public static Task EjecutarAsync()
    {
        Paso1VistaFrenteAInmutable();
        Paso2With();
        Paso3FotoDeUnObjetoMutable();
        Paso4RecordNoEsProfundo();
        Paso5ColeccionesInmutables();
        return Task.CompletedTask;
    }

    private static OrdenTrabajo NuevaOrden()
    {
        OrdenTrabajo orden = new(new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"));
        orden.Agregar(new TareaTaller("Cambio de aceite", 0.5m));
        orden.Agregar(new TareaTaller("Pastillas de freno", 1.5m));
        return orden;
    }

    private static void Paso1VistaFrenteAInmutable()
    {
        Console.WriteLine("\n--- Paso 1: vista de solo lectura frente a inmutable ---");
        OrdenTrabajo orden = NuevaOrden();
        IReadOnlyList<TareaTaller> vista = orden.Tareas;   // AsReadOnly: no se puede escribir A TRAVÉS de ella...
        Console.WriteLine($"Vista antes: {vista.Count} tareas");
        orden.Agregar(new TareaTaller("Alineación", 1m)); // ...pero el dueño sí cambia la lista de debajo
        Console.WriteLine($"Vista después de que la orden añada una tarea: {vista.Count} tareas (¡ha cambiado!)");

        ImmutableList<string> inmutable = ["Aceite", "Frenos"];
        ImmutableList<string> otra = inmutable.Add("Alineación");
        Console.WriteLine($"ImmutableList: original {inmutable.Count}, la devuelta por Add {otra.Count}");
    }

    private static void Paso2With()
    {
        Console.WriteLine("\n--- Paso 2: 'with' crea una copia modificada ---");
        Presupuesto vacio = new() { Vehiculo = "Seat León" };
        Presupuesto conLineas = vacio.ConLinea("Aceite", 27.5m).ConLinea("Frenos", 82.5m);
        Presupuesto rebajado = conLineas.ConDescuento(0.10m);

        Console.WriteLine($"vacío: {vacio.Total} € · con líneas: {conLineas.Total} € · rebajado: {rebajado.Total} €");
        Console.WriteLine($"¿conLineas cambió al rebajar? Descuento = {conLineas.Descuento}");
        try
        {
            _ = rebajado with { Descuento = 0.9m };   // el init valida también en 'with'
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine($"with {{ Descuento = 0.9 }} → {ex.GetType().Name}: la validación del init se ejecuta también al copiar");
        }
    }

    private static void Paso3FotoDeUnObjetoMutable()
    {
        Console.WriteLine("\n--- Paso 3: una foto inmutable de un objeto mutable ---");
        OrdenTrabajo orden = NuevaOrden();
        Presupuesto enviado = orden.Presupuestar();

        orden.Agregar(new TareaTaller("Embrague", 6m));
        orden.Deshacer();
        orden.Deshacer();

        Console.WriteLine($"La orden ahora tiene {orden.Tareas.Count} tarea(s); el presupuesto enviado sigue con {enviado.Lineas.Count}: {enviado.Total} €");
        foreach (LineaPresupuesto linea in enviado.Lineas)
        {
            Console.WriteLine($"  {linea.Concepto,-20} {linea.Importe,8:F2} €");
        }
    }

    private static void Paso4RecordNoEsProfundo()
    {
        Console.WriteLine("\n--- Paso 4: un record no es inmutable en profundidad ---");
        List<string> defectos = ["Luces"];
        RecordConLista ingenuo = new(defectos);
        InformeInspeccion informe = new("1234 BCD", false, DateTimeOffset.UnixEpoch, null, defectos);

        defectos.Add("Frenos");   // quien creó la lista la sigue teniendo

        Console.WriteLine($"Record sin copia: {string.Join(", ", ingenuo.Defectos)} (cambió desde fuera)");
        Console.WriteLine($"InformeInspeccion con copia: {string.Join(", ", informe.Defectos)}");
    }

    private static void Paso5ColeccionesInmutables()
    {
        Console.WriteLine("\n--- Paso 5: colecciones inmutables y congeladas ---");
        Console.WriteLine($"Tarifas (FrozenDictionary, {TarifasTaller.PrecioHora.GetType().Name}): {string.Join(", ", TarifasTaller.PrecioHora.Select(t => $"{t.Key} {t.Value} €/h"))}");

        // ImmutableList comparte estructura: Add no copia toda la lista (es un árbol), por eso es O(log n).
        // ImmutableArray es un array: leer es tan rápido como un array, pero Add copia TODO (O(n)). Para construir
        // muchos elementos se usa un builder y al final ToImmutable().
        ImmutableArray<string>.Builder builder = ImmutableArray.CreateBuilder<string>();
        builder.Add("1111 BCD");
        builder.Add("2222 BCD");
        ImmutableArray<string> matriculas = builder.ToImmutable();
        Console.WriteLine($"ImmutableArray construido con builder: {string.Join(", ", matriculas)}");
    }

    private sealed record RecordConLista(List<string> Defectos);
}

// ============================================================================
// Laboratorio de errores (avanzado 08)
// ============================================================================

// --- 1 · CS8852: una propiedad init solo se asigna al crear el objeto ---
// Presupuesto p = new() { Vehiculo = "Seat" };
// p.Descuento = 0.1m;

// --- 2 · CS9035: falta una propiedad 'required' al crear ---
// Presupuesto p = new() { Descuento = 0.1m };

// --- 3 · CS0191: un campo readonly solo se asigna en el constructor ---
// class Tarifa { private readonly decimal _precio; public void Cambiar() => _precio = 1; }

// --- 4 · CS0200: una propiedad calculada sin set no se puede asignar ---
// Presupuesto p = new() { Vehiculo = "Seat" };
// p.Total = 100m;
