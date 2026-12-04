namespace AutoShop.Store;

public sealed class Cuadrado : Pieza
{
    // Solo get: el lado se fija en el constructor y no se puede cambiar después.
    // Antes tenía set público y cuadrado.Lado = -5 se saltaba la validación.
    public decimal Lado { get; }

    public Cuadrado(decimal lado)
    {
        Lado = ValidarMedida(lado, nameof(lado));
    }

    public override string Nombre => "Cuadrado";

    // override: en una clase abstracta se SOBRESCRIBE; en una interfaz solo se implementa.
    public override decimal Area() => Lado * Lado;

    public override decimal Perimetro() => 4 * Lado;
}
