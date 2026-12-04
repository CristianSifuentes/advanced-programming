namespace AutoShop.Store;

public interface IRegistroInspeccion
{
    // Un indexador permite acceder a los elementos de un objeto
    // utilizando una sintaxis similar a la de un arreglo.
    string this[int index] { get; set; }
    int TotalObservaciones { get; }
}
