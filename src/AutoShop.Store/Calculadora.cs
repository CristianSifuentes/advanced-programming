namespace AutoShop.Store;

// Clase estática: no se puede instanciar (new Calculadora() da CS0712).
// - Todos sus miembros deben ser static (si no, CS0708).
// - Es sealed implícitamente: nadie puede heredar de ella (CS0709).
// - Se usa con el nombre de la clase: Calculadora.Suma(2, 3).
//
// Antes, Suma vivía en Coche como método de instancia, pero no usaba nada del coche
// (ni Marca, ni Modelo, ni this). Si un método no depende del objeto, es candidato a static.
public static class Calculadora
{
    // Sobrecarga dentro de una clase estática: funciona igual que en una clase normal.
    public static int Suma(int a, int b) => a + b;
    public static string Suma(string a, string b) => a + b;

    // Conversión de unidades: tampoco depende de ningún vehículo concreto.
    public const decimal KmPorMilla = 1.609344m;

    public static decimal KmhAMph(decimal kmh) => Math.Round(kmh / KmPorMilla, 1);
}
