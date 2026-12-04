namespace AutoShop.Store;

// Excepción que ENVUELVE a otra (InnerException).
// Camion.CargarDesdeAlbaran recibe texto ("12.000 kg") y lo convierte a número. Si falla,
// decimal.Parse lanza FormatException, un error de bajo nivel que no dice nada del negocio.
// Se traduce a un error del dominio, pero guardando la original dentro: no se pierde
// ni el mensaje ni la pila de llamadas de lo que falló de verdad.
public sealed class AlbaranInvalidoException : AutoShopException
{
    public string Texto { get; } = string.Empty;

    public AlbaranInvalidoException()
    {
    }

    public AlbaranInvalidoException(string message) : base(message)
    {
    }

    public AlbaranInvalidoException(string message, Exception innerException) : base(message, innerException)
    {
    }

    public AlbaranInvalidoException(string texto, FormatException innerException)
        : base($"El albarán indica una carga ilegible: '{texto}'.", innerException)
    {
        Texto = texto;
    }
}
