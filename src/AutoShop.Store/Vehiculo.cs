namespace AutoShop.Store;

// Clase abstracta: un "vehículo genérico" no existe; solo existen motos, coches, camiones...
// new Vehiculo() da CS0144. Sirve como tipo de variable y como base del código común.
public abstract class Vehiculo
{
    // Campo estático: existe UNA sola copia para toda la clase, no una por objeto.
    // Todos los vehículos (motos, coches, camiones...) comparten este contador.
    private static int _totalCreados;

    // Propiedad estática: se lee con el nombre de la clase, Vehiculo.TotalCreados.
    public static int TotalCreados => _totalCreados;

    // Método estático en una clase NO estática: no necesita ningún vehículo concreto.
    // Desde aquí NO se puede usar Marca, Modelo ni this (CS0120): no hay objeto.
    public static string Resumen() => $"Vehículos creados: {_totalCreados}";

    // Encapsulamiento de un INVARIANTE: "la velocidad actual nunca supera la máxima".
    // Con un { get; set; } automático, bajar la máxima dejaba un coche a 200 con máxima 120.
    // Ahora el setter protege la regla en los dos sentidos.
    //
    // Lección 34 · Antes había dos campos privados (_velocidadMaxima, _velocidadActual) escritos a mano.
    // Con la palabra clave 'field' (C# 14) el compilador crea el campo de cada propiedad, y ese campo
    // SOLO se ve dentro de los accesores de SU propiedad. Consecuencia: aquí ya no se puede escribir
    // directamente en el campo de VelocidadActual; hay que pasar por su setter, que también valida.
    // Antes, '_velocidadActual = value' se saltaba esa validación sin que nadie lo notara.
    public decimal VelocidadMaxima
    {
        get;   // get automático: devuelve 'field' (se puede mezclar un accesor automático y otro con cuerpo)
        set
        {
            // 0 se permite: Coche() crea un coche "en blanco" que se completa después.
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            field = value;

            if (VelocidadActual > value)
            {
                VelocidadActual = value;   // se recorta la actual, por su setter, para no romper la regla
            }
        }
    }

    // Math.Clamp hace los tres casos del antiguo if / else if / else: menor que 0 → 0, mayor que la máxima → la máxima.
    public decimal VelocidadActual
    {
        get;
        set => field = Math.Clamp(value, 0, VelocidadMaxima);
    }

    // ------------------------------------------------------------------------
    // Encapsulamiento: el velocímetro (ejemplo del artículo, corregido)
    // ------------------------------------------------------------------------
    // Los velocímetros reales marcan un poco MÁS de la velocidad real. Ese detalle queda
    // encapsulado: quien mira el velocímetro solo ve VelocidadMarcada, no sabe de dónde sale el +2.
    //
    // El artículo mete el +2 en el GET de VelocidadActual:
    //     set => _velocidadActual = value;   get => _velocidadActual + 2;
    // Eso rompe una regla básica de las propiedades: lo que guardas es lo que lees.
    //     v.VelocidadActual = 100;  v.VelocidadActual  → 102   (¡sorpresa!)
    //     v.VelocidadActual += 10;  → ahora vale 112, no 110 (se suma el error al guardar)
    // Por eso el valor real y el valor mostrado son DOS propiedades distintas.
    //
    // internal: visible en todo AutoShop.Store (y en AutoShop.Tests por InternalsVisibleTo),
    // pero NO en AutoShop.App. Es un detalle de calibración, no parte del contrato público.
    internal const decimal ErrorVelocimetro = 2m;

    // Propiedad calculada de solo lectura: no tiene campo propio, se recalcula en cada lectura.
    // Parado (0 km/h) el velocímetro marca 0, no 2.
    public decimal VelocidadMarcada => VelocidadActual == 0 ? 0 : VelocidadActual + ErrorVelocimetro;

    // protected set: desde fuera se lee, pero solo la jerarquía de Vehiculo puede cambiarlo.
    // Antes era { get; set; } y moto.NumeroRuedas = 7 compilaba. Triciclo.AsignarRuedas() sigue
    // funcionando porque Triciclo es una derivada.
    public int NumeroRuedas { get; protected set; }

    // init: se asigna al crear el objeto (constructor o inicializador { Marca = ... }) y después
    // queda fija. Una moto no cambia de marca a mitad de su vida.
    //   new Coche { Marca = "Audi" }   ✅      coche.Marca = "Audi";   ❌ CS8852
    // Por debajo: el accesor sigue siendo un método set_Marca, marcado con modreq(IsExternalInit);
    // el compilador solo deja llamarlo durante la inicialización.
    public string Marca { get; init; } = string.Empty;

    public string Modelo { get; init; } = string.Empty;

    // protected: solo las derivadas pueden llamar a los constructores (vía : base(...)).
    protected Vehiculo()
    {
        _totalCreados++;   // un constructor de instancia SÍ puede tocar lo estático
    }

    protected Vehiculo(
        string marca,
        string modelo,
        decimal velocidadMaxima,
        int numeroRuedas)
        : this()   // reutiliza el constructor que cuenta, para no contar dos veces
    {
        Marca = marca;
        Modelo = modelo;
        VelocidadMaxima = velocidadMaxima;
        NumeroRuedas = numeroRuedas;
    }

    // Propiedad abstracta: sin implementación; cada derivada está obligada a darla.
    public abstract string Tipo { get; }

    // Método plantilla: el formato es común (vive aquí) y el detalle lo aporta cada derivada.
    public string MostrarInformacion() =>
        $"[{Tipo}] {Marca} {Modelo} · {VelocidadMaxima} km/h · {NumeroRuedas} ruedas · {DetalleEspecifico()}";

    // sealed override en la BASE (lección 5): Vehiculo sobrescribe object.ToString() y lo sella.
    // Así TODOS los vehículos se imprimen con el mismo formato (el del método plantilla).
    // Una derivada que quiera cambiar lo que se ve no toca ToString: sobrescribe DetalleEspecifico().
    //   - Sigue siendo polimórfico: object o = moto; o.ToString() ejecuta ESTA versión.
    //   - Pero la cadena de overrides se corta aquí: en Moto, "override ToString" da CS0239.
    // Es la forma de decir "esto es parte del diseño, no un punto de extensión".
    public sealed override string ToString() => MostrarInformacion();

    // protected abstract: obligatorio en las derivadas, pero invisible desde fuera de la jerarquía.
    // Al sobrescribirlo, la derivada debe mantener protected (cambiarlo da CS0507).
    protected abstract string DetalleEspecifico();

    // Lección 21 · Deconstruct: permite "desmontar" un vehículo en variables, igual que una tupla.
    //   var (marca, modelo) = moto;      →  el compilador llama a moto.Deconstruct(out marca, out modelo)
    // No hace falta interfaz: el compilador busca un método con ese nombre y parámetros out (patrón).
    // Los record (como ResumenVehiculo) lo generan solos para sus parámetros posicionales.
    public void Deconstruct(out string marca, out string modelo)
    {
        marca = Marca;
        modelo = Modelo;
    }

    // Sobrecarga con tres valores: se elige por el NÚMERO de variables de la izquierda.
    public void Deconstruct(out string marca, out string modelo, out decimal velocidadMaxima)
    {
        (marca, modelo) = this;   // reutiliza el de dos (deconstrucción dentro de la propia clase)
        velocidadMaxima = VelocidadMaxima;
    }

    // virtual (no abstract): hay un comportamiento por defecto que las derivadas PUEDEN cambiar.
    public virtual void Acelerar()
    {
        Console.WriteLine("Acelerando vehículo...");
    }
    
    // se agrego un método sobrecargado para acelerar con un incremento específico
    public void Acelerar(decimal incremento) => VelocidadActual += incremento;
}