namespace AutoShop.Store;

public class Camion : VehiculoMotorizado
{
    public decimal CapacidadCarga { get; }         // kilogramos
    public int NumeroEjes { get; }

    // Encapsulamiento: la carga solo cambia con Cargar() y Descargar().
    public decimal CargaActual { get; private set; }

    public Camion(
        string marca,
        string modelo,
        decimal velocidadMaxima,
        decimal potenciaMotor,
        string tipoCombustible,
        decimal capacidadCarga,
        int numeroEjes)
        // Un camión lleva 2 ruedas en el eje delantero y 4 en cada eje trasero.
        : base(marca, modelo, velocidadMaxima, 2 + (numeroEjes - 1) * 4, potenciaMotor, tipoCombustible)
    {
        if (numeroEjes < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroEjes), "Un camión necesita al menos 2 ejes.");
        }

        CapacidadCarga = Validar.MayorQueCero(capacidadCarga, nameof(capacidadCarga));
        NumeroEjes = numeroEjes;
    }

    public override string Tipo => "Camión";

    protected override string DetalleEspecifico() =>
        $"{NumeroEjes} ejes, {PotenciaMotor} hp, carga {CargaActual}/{CapacidadCarga} kg";

    // Obligatorio: si se omite, el compilador da CS0534 (no implementa el miembro abstracto).
    // sealed override: una clase que herede de Camion no podrá volver a sobrescribir Arrancar().
    public sealed override void Arrancar()
    {
        MotorEncendido = true;
        Console.WriteLine($"Arrancando camión {Marca} {Modelo}: motor {TipoCombustible} de {PotenciaMotor} hp.");
    }

    public override void Acelerar()
    {
        Console.WriteLine(CargaActual > CapacidadCarga / 2
            ? "Acelerando camión despacio (va cargado)..."
            : "Acelerando camión...");
    }

    public void Cargar(decimal kilos)
    {
        Validar.MayorQueCero(kilos, nameof(kilos));

        if (CargaActual + kilos > CapacidadCarga)
        {
            // Lección 12: antes era InvalidOperationException con el dato metido en el texto.
            // Ahora es una excepción del dominio con los datos como propiedades.
            throw new CargaExcedidaException(kilos, CargaActual, CapacidadCarga);
        }

        CargaActual += kilos;
    }

    // Patrón Try (lección 12): para los casos ESPERABLES no se usan excepciones.
    // "¿Cabe esta carga?" es una pregunta normal, no un error: se responde con un bool.
    // Lanzar y atrapar una excepción cuesta del orden de microsegundos (se captura la pila de llamadas);
    // un if cuesta nanosegundos. Es lo mismo que int.Parse (lanza) frente a int.TryParse (devuelve bool).
    public bool TryCargar(decimal kilos)
    {
        if (kilos <= 0 || CargaActual + kilos > CapacidadCarga)
        {
            return false;
        }

        CargaActual += kilos;
        return true;
    }

    // Traduce un error técnico (FormatException) a uno del dominio, sin perder el original.
    public void CargarDesdeAlbaran(string kilosTexto)
    {
        decimal kilos;
        try
        {
            kilos = decimal.Parse(kilosTexto, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (FormatException ex)
        {
            throw new AlbaranInvalidoException(kilosTexto, ex);   // ex queda en InnerException
        }

        Cargar(kilos);   // fuera del try: un CargaExcedidaException NO debe convertirse en "albarán ilegible"
    }

    public void Descargar() => CargaActual = 0;

    public override void Inspeccionar()
    {
        Console.WriteLine($"Inspeccionando camión: {Marca} {Modelo}");
        Console.WriteLine($"Ejes: {NumeroEjes} ({NumeroRuedas} ruedas), carga: {CargaActual}/{CapacidadCarga} kg");
    }
}
