namespace AutoShop.Store;

// Clase abstracta que implementa una interfaz:
// - IPieza es el contrato público (lo que cualquiera puede pedirle a una pieza).
// - Pieza aporta lo que una interfaz no puede tener: constructor, validación compartida y código común.
public abstract class Pieza : IPieza
{
    // Abstracta + interfaz: Pieza acepta el contrato de IPieza, pero deja
    // la implementación de Area() y Perimetro() a cada figura.
    public abstract decimal Area();
    public abstract decimal Perimetro();

    public abstract string Nombre { get; }

    // Método concreto (implementación por defecto): todas las figuras lo heredan.
    public string Describir() => $"{Nombre} -> Área: {Area()}, Perímetro: {Perimetro()}";

    // protected static: una utilidad común solo para las derivadas.
    // Un miembro estático dentro de una clase NO estática (incluso abstracta): convive con los de instancia.
    // Delega en la clase estática Validar para no repetir la regla.
    protected static decimal ValidarMedida(decimal valor, string nombreParametro) =>
        Validar.MayorQueCero(valor, nombreParametro);
}
