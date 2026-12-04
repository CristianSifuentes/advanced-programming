using AutoShop.Store;
using AutoShop.Store.Comparacion;
using AutoShop.Store.Presupuestos;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 16 · Comparar objetos en C#
// https://www.netmentor.es/entrada/comparar-objetos
//
// "¿Son iguales?" tiene varias respuestas según el tipo:
//   clase sin más          igualdad por REFERENCIA: el mismo objeto en memoria (Vehiculo: una entidad)
//   clase con Equals       la que decida (Cliente: el mismo NIF, curso intermedio)
//   record / record struct igualdad por VALOR generada: compara propiedad a propiedad... con Equals de cada una
//   IEqualityComparer<T>   una igualdad "a medida" solo para una operación (MismoModelo)
//
// En el proyecto:
//   InformeInspeccion / Presupuesto   Equals y GetHashCode a mano: la generada comparaba sus LISTAS por referencia
//   Presupuesto.Diferencias            comparar dos versiones y decir qué cambió
//   Matricula : IComparable            el orden natural es la antigüedad (letras primero), no el del texto
//   ComparadoresVehiculos              MismoModelo (Distinct, HashSet...) y PorMarcaYModelo (Sort)
//
// Matices respecto al artículo:
//   - Un record con una colección dentro NO compara el contenido de la colección. Es el error más común con records.
//   - Equals y GetHashCode van siempre juntos y con los mismos datos; si no, Dictionary y HashSet fallan en silencio.
//   - Para los TESTS no hace falta tocar Equals del dominio: Assert.Equivalent compara la estructura.
// ============================================================================
public static class Avanzado16CompararObjetos
{
    public static Task EjecutarAsync()
    {
        Paso1ReferenciaFrenteAValor();
        Paso2ElRecordConUnaLista();
        Paso3LaClaveQueCambia();
        Paso4OrdenNatural();
        Paso5IgualdadAMedida();
        Paso6QueHaCambiado();
        return Task.CompletedTask;
    }

    private static void Paso1ReferenciaFrenteAValor()
    {
        Console.WriteLine("\n--- Paso 1: referencia frente a valor ---");
        Coche a = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera");
        Coche b = new("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera");
        Console.WriteLine($"Dos Coche con los mismos datos: Equals = {a.Equals(b)} (son DOS coches: entidad, igualdad por referencia)");

        Cliente ana = new("12345678z", "Ana");
        Cliente anaDeNuevo = new("12345678Z", "Ana García");
        Console.WriteLine($"Dos Cliente con el mismo NIF: == {ana == anaDeNuevo} · ReferenceEquals {ReferenceEquals(ana, anaDeNuevo)}");

        Matricula m1 = Matricula.Parse("1234-bcd");
        Matricula m2 = Matricula.Parse("1234 BCD");
        Console.WriteLine($"Dos Matricula (record struct): == {m1 == m2} (valor)");
    }

    private static void Paso2ElRecordConUnaLista()
    {
        Console.WriteLine("\n--- Paso 2: un record con una lista dentro ---");
        DateTimeOffset hoy = DateTimeOffset.UnixEpoch;
        InformeInspeccion uno = new("1234 BCD", false, hoy, hoy.AddDays(30), ["Frenos"]);
        InformeInspeccion otro = new("1234 BCD", false, hoy, hoy.AddDays(30), ["Frenos"]);
        Console.WriteLine($"InformeInspeccion (Equals a mano): iguales = {uno == otro} · en un HashSet: {new HashSet<InformeInspeccion> { uno, otro }.Count} elemento(s)");

        RecordIngenuo r1 = new("1234 BCD", ["Frenos"]);
        RecordIngenuo r2 = new("1234 BCD", ["Frenos"]);
        Console.WriteLine($"Record generado con la misma lista de contenido: iguales = {r1 == r2} (compara las listas por REFERENCIA)");
    }

    // Paso 3: un objeto como clave de diccionario cuyo hash cambia después de meterlo. No se pierde... pero no se encuentra.
    private static void Paso3LaClaveQueCambia()
    {
        Console.WriteLine("\n--- Paso 3: una clave mutable ---");
        PlazaMutable plaza = new() { Numero = 7 };
        Dictionary<PlazaMutable, string> ocupacion = new() { [plaza] = "1234 BCD" };
        plaza.Numero = 8;   // cambia su hash: el diccionario la guardó en el cubo del 7
        Console.WriteLine($"Tras cambiar la clave: ContainsKey = {ocupacion.ContainsKey(plaza)} · pero Count = {ocupacion.Count}");
        Console.WriteLine("Por eso las claves deben ser inmutables (Matricula, string, record con init).");
    }

    private static void Paso4OrdenNatural()
    {
        Console.WriteLine("\n--- Paso 4: el orden natural de una matrícula ---");
        string[] textos = ["0001 BBC", "9999 BBB", "0000 BBC", "5000 BBB"];
        Console.WriteLine($"Como texto:      {string.Join(" < ", textos.Order(StringComparer.Ordinal))}");
        Console.WriteLine($"Como Matricula:  {string.Join(" < ", textos.Select(Matricula.Parse).Order())}  (antigüedad)");
    }

    private static void Paso5IgualdadAMedida()
    {
        Console.WriteLine("\n--- Paso 5: igualdad a medida para una operación ---");
        VehiculoMotorizado[] enElTaller =
        [
            new Coche("Seat", "León", 220m, 4, 150m, "Gasolina", "Delantera"),
            new Coche("SEAT", "león", 190m, 4, 110m, "Diésel", "Delantera"),
            new Moto("Ducati", "Monster", 250m, 2, 111m, "Gasolina", 937),
        ];
        Console.WriteLine($"Vehículos: {enElTaller.Length} · Distinct(): {enElTaller.Distinct().Count()} · Distinct(MismoModelo): {enElTaller.Distinct(ComparadoresVehiculos.MismoModelo).Count()}");
    }

    private static void Paso6QueHaCambiado()
    {
        Console.WriteLine("\n--- Paso 6: ¿qué ha cambiado entre dos presupuestos? ---");
        Presupuesto aceptado = new Presupuesto { Vehiculo = "Seat León" }.ConLinea("Frenos", 82.5m).ConLinea("Aceite", 27.5m).ConLinea("Filtro", 12m);
        Presupuesto nuevo = aceptado.SinLinea("Filtro").SinLinea("Frenos").ConLinea("Frenos", 95m).ConLinea("Embrague", 600m);
        foreach (CambioPresupuesto cambio in aceptado.Diferencias(nuevo))
        {
            Console.WriteLine(cambio switch
            {
                { Antes: null } => $"  + {cambio.Concepto}: {cambio.Despues:F2} €",
                { Despues: null } => $"  - {cambio.Concepto}: {cambio.Antes:F2} €",
                _ => $"  ~ {cambio.Concepto}: {cambio.Antes:F2} € → {cambio.Despues:F2} €",
            });
        }
    }

    private sealed record RecordIngenuo(string Matricula, IReadOnlyList<string> Defectos);

    private sealed class PlazaMutable
    {
        public int Numero { get; set; }

        public override bool Equals(object? obj) => obj is PlazaMutable otra && otra.Numero == Numero;

        public override int GetHashCode() => Numero.GetHashCode();
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 16)
// ============================================================================

// --- 1 · CS0019: un struct normal no tiene == (un record struct sí lo genera) ---
// struct P { public int X; }   ...   bool igual = new P() == new P();

// --- 2 · CS0659 (aviso, aquí error): una clase con Equals pero sin GetHashCode ---
// sealed class C { public int X; public override bool Equals(object? o) => o is C c && c.X == X; }

// --- 3 · CS8851 (aviso, aquí error): un record con Equals(R?) a mano pero sin GetHashCode ---
// sealed record R(int X) { public bool Equals(R? o) => true; }

// --- 4 · CS8872: en un record que se puede heredar, Equals(R?) debe ser virtual ---
// record R(int X) { public bool Equals(R? o) => true; }

// --- 5 · CS0111: Equals(object) de un record lo genera el compilador; no se puede escribir otro ---
// record R(int X) { public override bool Equals(object? o) => true; }
