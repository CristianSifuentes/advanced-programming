namespace AutoShop.Store;

// Clase abstracta: representa un concepto incompleto.
// - No se puede instanciar: new VehiculoMotorizado(...) da CS0144.
// - Puede tener estado, constructores y métodos con código (como una clase normal).
// - Puede declarar métodos abstractos: sin cuerpo, cada derivada está obligada a implementarlos.
//
// Clase abstracta que implementa una interfaz: acepta el contrato IInspeccionable,
// pero deja Inspeccionar() abstracto para que cada vehículo lo implemente.
public abstract class VehiculoMotorizado : Vehiculo, IInspeccionable
{
    public decimal PotenciaMotor { get; }          // caballos de fuerza (hp)
    public string TipoCombustible { get; }

    // protected set: solo esta clase y sus derivadas cambian el estado del motor.
    public bool MotorEncendido { get; protected set; }

    // Lección 24: referencia que PUEDE ser null (Cliente?): un coche en exposición no tiene dueño.
    // Quien la use está obligado por el compilador a contemplar el null (?. ?? is not null...).
    public Cliente? Propietario { get; set; }

    // protected: solo las derivadas pueden llamarlo (a través de : base(...)).
    protected VehiculoMotorizado(
        string marca,
        string modelo,
        decimal velocidadMaxima,
        int numeroRuedas,
        decimal potenciaMotor,
        string tipoCombustible)
        : base(marca, modelo, velocidadMaxima, numeroRuedas)
    {
        // Llamada a un método estático: Clase.Metodo(...), sin crear ningún objeto Validar.
        PotenciaMotor = Validar.MayorQueCero(potenciaMotor, nameof(potenciaMotor));
        TipoCombustible = tipoCombustible;
    }

    // Método abstracto: la base dice QUÉ hay que hacer; cada vehículo decide CÓMO.
    public abstract void Arrancar();

    // Viene de IInspeccionable. Al ser abstract, la obligación pasa a las derivadas,
    // que lo implementan con override (ya no necesitan declarar la interfaz).
    public abstract void Inspeccionar();

    // Método concreto: todas las derivadas lo heredan tal cual.
    public void Apagar()
    {
        MotorEncendido = false;
        VelocidadActual = 0;
        Console.WriteLine($"{Marca} {Modelo}: motor apagado.");
    }
}
