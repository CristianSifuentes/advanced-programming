namespace AutoShop.Store;

// Antes heredaba de Mixto, que solo aportaba TipoCombustible.
// Ahora ese dato está en VehiculoMotorizado, y Mixto ya no hace falta.
// sealed (lección 5): nadie necesita derivar de Triciclo, así que se cierra.
// Regla de diseño: "diseña para la herencia o prohíbela". Una clase abierta es una promesa
// (las derivadas dependerán de qué métodos son virtual y en qué orden se llaman), y
// sellarla DESPUÉS rompe a quien ya herede de ella. Quitar sealed más tarde no rompe a nadie.
//
// Moto, en cambio, se deja abierta a propósito: en la lección de mocks (18) veremos que las
// librerías de mocking crean una clase derivada en tiempo de ejecución, y eso no se puede
// hacer con una clase sellada.
public sealed class Triciclo : VehiculoMotorizado
{
    public string TipoManillar { get; set; } = string.Empty;

    public Triciclo(
        string marca,
        string modelo,
        decimal velocidadMaxima,
        decimal potenciaMotor,
        string tipoCombustible,
        string tipoManillar)
        : base(marca, modelo, velocidadMaxima, 3, potenciaMotor, tipoCombustible)
    {
        TipoManillar = tipoManillar;
    }

    public void AsignarRuedas()
    {
        NumeroRuedas = 3;
    }

    public override string Tipo => "Triciclo";

    protected override string DetalleEspecifico() => $"{TipoCombustible}, manillar {TipoManillar}";

    public override void Acelerar()
    {
        Console.WriteLine("Acelerando triciclo...");
    }

    public override void Arrancar()
    {
        MotorEncendido = true;
        Console.WriteLine($"Arrancando triciclo {Marca} {Modelo}: motor {TipoCombustible}.");
    }

    public override void Inspeccionar()
    {
        Console.WriteLine($"Inspeccionando triciclo: {Marca} {Modelo}");
        Console.WriteLine($"Tipo de manillar: {TipoManillar}");
        Console.WriteLine($"Combustible: {TipoCombustible}");
        Console.WriteLine($"Número de ruedas: {NumeroRuedas}");
    }
}