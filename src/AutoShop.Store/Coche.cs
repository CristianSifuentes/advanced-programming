namespace AutoShop.Store;

public sealed class Coche : VehiculoMotorizado
{
    public string Traccion { get; set; } = string.Empty;

    //firma de un método; el retorno no cuenta
    // el retorno no es parte de la firma del método, por lo que no se puede sobrecargar un método solo 
    // cambiando el tipo de retorno
    // Constructor por defecto.
    // VehiculoMotorizado no tiene constructor vacío (exige una potencia válida),
    // así que este encadena con : this(...) al otro constructor de Coche con valores por defecto.
    public Coche()
        : this(string.Empty, string.Empty, 0m, 4, 100m, "Gasolina", string.Empty)
    {
    }

    // Constructor con parámetros: es otra sobrecarga del constructor de Coche,
    // que llama al de la clase base con : base(...).
    public Coche(
        string marca,
        string modelo,
        decimal velocidadMaxima,
        int numeroRuedas,
        decimal potenciaMotor,
        string tipoCombustible,
        string traccion)
        : base(marca, modelo, velocidadMaxima, numeroRuedas, potenciaMotor, tipoCombustible)
    {
        Traccion = traccion;
    }

    // Lección 23 · Un array de STRUCTS dentro de una CLASE.
    // El array es un objeto en el heap, y los 4 Neumatico van DENTRO de él, uno detrás de otro
    // (no son 4 objetos sueltos con 4 referencias). Un struct no vive "siempre en el stack":
    // vive donde vive lo que lo contiene. Aquí, en el heap, dentro del array, dentro del coche.
    private readonly Neumatico[] _neumaticos = [Neumatico.Nuevo, Neumatico.Nuevo, Neumatico.Nuevo, Neumatico.Nuevo];

    // Se devuelve una vista de solo lectura (lección 3): leer un Neumatico da una COPIA del valor.
    // Ojo: 'IReadOnlyList<Neumatico> Neumaticos => _neumaticos;' NO bastaría: el objeto devuelto
    // seguiría siendo el array (una referencia al MISMO objeto) y '(Neumatico[])coche.Neumaticos'
    // permitiría escribir en él. AsReadOnly() envuelve el array en un objeto que no deja escribir.
    // Lección 34 · Inicialización perezosa con 'field': se crea la vista la primera vez que se pide.
    // Antes: un campo '_vistaNeumaticos' aparte, visible (y modificable) desde toda la clase.
    public IReadOnlyList<Neumatico> Neumaticos => field ??= _neumaticos.AsReadOnly();

    public void CambiarNeumatico(int posicion, Neumatico nuevo) => _neumaticos[posicion] = nuevo;

    // _neumaticos[i] = ... escribe DIRECTAMENTE en el elemento del array (un array da acceso a la variable).
    public void InflarTodos()
    {
        for (int i = 0; i < _neumaticos.Length; i++)
        {
            _neumaticos[i] = _neumaticos[i].Inflado();
        }
    }

    // Lección 31 · Extras del coche como enum [Flags]: un solo campo de 2 bytes guarda los 8 extras.
    public Equipamiento Equipamiento { get; private set; }

    // |= enciende bits (los que ya estaban, siguen).
    public void Equipar(Equipamiento extras)
    {
        if (!extras.EsValido)
        {
            throw new ArgumentOutOfRangeException(nameof(extras), extras, "Hay bits que no corresponden a ningún extra.");
        }

        Equipamiento |= extras;
    }

    // &= ~ apaga bits: ~extras invierte la máscara (1 donde NO está el extra) y & conserva el resto.
    public void Desmontar(Equipamiento extras) => Equipamiento &= ~extras;

    public override string Tipo => "Coche";

    protected override string DetalleEspecifico() => $"tracción {Traccion}";

    public override void Acelerar()
    {
        Console.WriteLine("Acelerando automóvil...");

        
    }

    public override void Arrancar()
    {
        MotorEncendido = true;
        Console.WriteLine($"Arrancando coche {Marca} {Modelo}: motor {TipoCombustible} de {PotenciaMotor} hp.");
    }

    public override void Inspeccionar()
    {
        Console.WriteLine($"Inspeccionando coche: {Marca} {Modelo}");
        Console.WriteLine($"Tracción: {Traccion}");
    }
}