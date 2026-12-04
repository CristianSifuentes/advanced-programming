namespace AutoShop.Store;

public class Document: IImprimible, IExportable
{
    void IImprimible.Ejecutar()
    {
        Console.WriteLine("Ejecutando la impresión del documento...");
    }

    /// Estamos indicando explícitamente a qué interfaz pertenece cada implementación.
    // Esto permite que una misma clase tenga dos comportamientos diferentes para métodos que comparten nombre y firma.
    void IExportable.Ejecutar()
    {
        Console.WriteLine("Ejecutando la exportación del documento...");
    }

}