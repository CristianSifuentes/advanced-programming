namespace AutoShop.Store;

public sealed class Rectangulo : Pieza
{
    public decimal Base { get; }
    public decimal Altura { get; }

    public Rectangulo(decimal @base, decimal altura)
    {
        Base = ValidarMedida(@base, nameof(@base));
        Altura = ValidarMedida(altura, nameof(altura));
    }

    public override string Nombre => "Rectángulo";

    public override decimal Area() => Base * Altura;

    public override decimal Perimetro() => 2 * (Base + Altura);
}
