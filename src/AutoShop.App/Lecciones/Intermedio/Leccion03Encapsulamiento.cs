using AutoShop.Store;

namespace AutoShop.App.Lecciones;

// ============================================================================
// Lección 3 del curso · Encapsulamiento
// https://www.netmentor.es/entrada/encapsulamiento-poo
//
// Encapsular = dar a cada miembro el acceso MÍNIMO que necesita, y que el estado de un
// objeto solo cambie por caminos que la propia clase controla (y valida).
// ============================================================================
public static class Leccion03Encapsulamiento
{
    public static void Ejecutar()
    {
        Console.WriteLine("\n=== Lección 3 · Encapsulamiento ===");

        Paso1Velocimetro();
        Paso2Invariantes();
        Paso3Colecciones();
        Paso4ModificadoresDeAcceso();
    }

    // Paso 1: lógica oculta detrás de una propiedad (el ejemplo del artículo, corregido).
    private static void Paso1Velocimetro()
    {
        Console.WriteLine("\n--- Paso 1: velocímetro ---");
        Coche coche = new("Seat", "León", 230m, 4, 150m, "Gasolina", "Delantera");

        coche.VelocidadActual = 100m;
        Console.WriteLine($"Velocidad real: {coche.VelocidadActual} km/h · el velocímetro marca: {coche.VelocidadMarcada} km/h");

        // Lo que guardas es lo que lees: VelocidadActual no se "contamina" con el error del velocímetro.
        coche.VelocidadActual += 10m;
        Console.WriteLine($"Tras +10: real {coche.VelocidadActual}, marcada {coche.VelocidadMarcada}");   // 110 / 112

        // El setter de VelocidadActual también encapsula una regla: nunca por encima de la máxima.
        coche.VelocidadActual = 999m;
        Console.WriteLine($"Pido 999 → real {coche.VelocidadActual} (la máxima del coche)");

        // coche.VelocidadMarcada = 50m;              // ❌ CS0200: solo tiene get
        // _ = Vehiculo.ErrorVelocimetro;            // ❌ CS0117: 'Vehiculo' no contiene una definición
        // Ojo: no es CS0122 ("inaccesible") sino CS0117 ("no existe"). Desde OTRO ensamblado el
        // compilador ni siquiera ve los miembros internal: AutoShop.App compila contra el ensamblado
        // de referencia de AutoShop.Store, y para App ese miembro simplemente no está.
    }

    // Paso 2: cerrar los setters que dejaban romper el objeto desde fuera.
    private static void Paso2Invariantes()
    {
        Console.WriteLine("\n--- Paso 2: invariantes protegidos ---");
        Moto moto = new("Honda", "CBR650R", 220m, 2, 95m, "Gasolina", 649);

        // a) La regla "actual <= máxima" se mantiene aunque cambie la máxima.
        moto.VelocidadActual = 200m;
        moto.VelocidadMaxima = 120m;   // p. ej. al ponerle un limitador
        Console.WriteLine($"Máxima {moto.VelocidadMaxima} → la actual se recorta a {moto.VelocidadActual}");

        // b) Un valor imposible se rechaza en el mismo sitio donde vive el dato.
        try
        {
            moto.VelocidadMaxima = -1m;
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine($"VelocidadMaxima = -1 → {ex.GetType().Name}");
        }

        // c) Marca y Modelo son init: se dan al crear y ya no cambian.
        Coche coche = new() { Marca = "Audi", Modelo = "A3" };
        Console.WriteLine($"Creado con inicializador: {coche.Marca} {coche.Modelo}, {coche.NumeroRuedas} ruedas");

        // moto.Marca = "Yamaha";            // ❌ CS8852: Marca es init, solo se asigna al crear el objeto
        // moto.NumeroRuedas = 7;            // ❌ CS0272: el set es protected (solo Vehiculo y derivadas)
    }

    // Paso 3: encapsular una colección. La lista interna no sale nunca de RegistroInspeccion.
    private static void Paso3Colecciones()
    {
        Console.WriteLine("\n--- Paso 3: colecciones de solo lectura ---");
        RegistroInspeccion registro = new();
        registro.Agregar("Frenos correctos");

        IReadOnlyList<string> vista = registro.Observaciones;
        Console.WriteLine($"Observaciones: {vista.Count}");

        // La vista está "en vivo": no es una copia.
        registro.Agregar("Luces correctas");
        Console.WriteLine($"Tras Agregar, la misma vista ve: {vista.Count}");

        // ¿Y si intento saltarme el contrato con un cast? No hay una List detrás.
        Console.WriteLine($"¿Es una List<string>? {vista is List<string>}");          // False
        Console.WriteLine($"Tipo real: {vista.GetType().Name}");                      // ReadOnlyCollection`1

        // Ni siquiera a través de una interfaz que sí tiene Add:
        try
        {
            ((ICollection<string>)vista).Add("Truco");
        }
        catch (NotSupportedException)
        {
            Console.WriteLine("((ICollection<string>)vista).Add(...) → NotSupportedException");
        }

        // registro.Observaciones.Add("x");   // ❌ CS1061: IReadOnlyList<string> no tiene Add
        // registro._observaciones.Clear();   // ❌ CS1061: desde otro ensamblado lo private ni se ve
        // (dentro de AutoShop.Store, en otra clase, el mismo código daría CS0122: "inaccesible").
    }

    // Paso 4: los seis modificadores de acceso, probados desde OTRO ensamblado (AutoShop.App).
    // La tabla completa está en AutoShop.Store/Concesionario.cs.
    private static void Paso4ModificadoresDeAcceso()
    {
        Console.WriteLine("\n--- Paso 4: modificadores de acceso ---");
        const decimal coste = 30000m;

        // Otra clase en App (esta): solo ve lo public.
        Concesionario generico = new("Centro", 0.15m);
        Console.WriteLine($"{generico.Nombre}: precio de venta {generico.PrecioVenta(coste)} · {generico.Ficha()}");

        // Derivada en Store: usa private protected, internal, protected...
        ConcesionarioOficial oficial = new("Oficial");
        Console.WriteLine($"{oficial.Nombre}: promoción {oficial.PrecioPromocion(coste)}");

        // Derivada en App: protected y protected internal sí; internal y private protected no.
        Franquicia franquicia = new("Norte");
        Console.WriteLine($"{franquicia.Nombre}: precio franquicia {franquicia.PrecioFranquicia(coste)}");

        // _ = generico.DescuentoMaximo;      // ❌ CS0122: protected internal, y aquí no soy derivada ni estoy en Store
        // _ = generico.CodigoInterno;        // ❌ CS1061: internal de AutoShop.Store
        //
        // ¿Por qué uno da CS0122 ("inaccesible") y otro CS1061 ("no existe")?
        // App compila contra el ensamblado de REFERENCIA de Store, que solo lleva lo que alguien de fuera
        // podría llegar a usar. DescuentoMaximo está (una derivada de App puede usarlo): el compilador lo
        // ve y dice "no tienes acceso". CodigoInterno (internal) no está: para App no existe.
    }
}

// Derivada de Concesionario en OTRO ensamblado.
internal sealed class Franquicia : Concesionario
{
    public Franquicia(string nombre) : base(nombre, 0.10m)
    {
    }

    public decimal PrecioFranquicia(decimal coste)
    {
        decimal precio = PrecioVenta(coste);              // public ✅
        precio += Comision(precio);                       // protected ✅ (soy derivada)

        // precio = AplicarRebajaFabrica(precio);       // ❌ CS0122: private protected → derivada, pero de OTRO ensamblado
        // _ = CodigoInterno;                           // ❌ CS0103: internal → desde App el nombre ni existe

        return Math.Round(precio * (1 - DescuentoMaximo), 2);   // protected internal ✅ (por la parte "protected")
    }
}
