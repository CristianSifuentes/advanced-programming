namespace AutoShop.Store.Extensions;

// Sintaxis NUEVA (C# 14, .NET 10+): bloques 'extension'.
// Además de métodos, permite PROPIEDADES de extensión, que la sintaxis clásica con 'this' no permite.
// Por dentro el compilador sigue generando métodos estáticos (get_PorcentajeCarga(Camion)).
public static class CamionExtensions
{
    extension(Camion camion)
    {
        public decimal PorcentajeCarga => Math.Round(camion.CargaActual / camion.CapacidadCarga * 100, 1);

        public bool EstaLleno => camion.CargaActual == camion.CapacidadCarga;
    }
}
