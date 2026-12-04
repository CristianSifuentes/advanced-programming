using System.Globalization;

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
    // Avanzado 14 · Antes no recibía formato: los decimales salían con la coma o el punto de la máquina ("10,0" en
    // España, "10.0" en EE. UU.) y un test que esperaba "10.0" fallaba según dónde se ejecutara. Ahora quien
    // muestra el texto dice en qué cultura; sin indicarla, la del hilo actual (como el resto de .NET).
    public string Describir(IFormatProvider? formato = null) =>
        string.Create(formato ?? CultureInfo.CurrentCulture, $"{Nombre} -> Área: {Area()}, Perímetro: {Perimetro()}");

    // protected static: una utilidad común solo para las derivadas.
    // Un miembro estático dentro de una clase NO estática (incluso abstracta): convive con los de instancia.
    // Delega en la clase estática Validar para no repetir la regla.
    protected static decimal ValidarMedida(decimal valor, string nombreParametro) =>
        Validar.MayorQueCero(valor, nombreParametro);
}
