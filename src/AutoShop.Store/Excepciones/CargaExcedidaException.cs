namespace AutoShop.Store;

// Excepción personalizada con DATOS: además del mensaje, lleva el contexto del error en propiedades.
// Quien la atrapa no tiene que "leer" el texto del mensaje para saber cuánto sobraba:
//   catch (CargaExcedidaException ex) when (ex.Exceso < 500) { ... }
//
// Decisión de diseño: hereda de AutoShopException, NO de InvalidOperationException (que es lo que
// lanzaba Camion.Cargar antes). C# solo permite UNA clase base, así que hay que elegir:
//   - de InvalidOperationException → los catch antiguos la seguirían atrapando (compatibilidad).
//   - de AutoShopException → se agrupa con los demás errores del dominio.   ← elegida
//
// sealed: es un caso concreto; no tiene sentido derivar de ella (lección 5).
public sealed class CargaExcedidaException : AutoShopException
{
    public decimal KilosSolicitados { get; }
    public decimal CargaActual { get; }
    public decimal Capacidad { get; }

    // Propiedad calculada: lo que no cabe.
    public decimal Exceso => CargaActual + KilosSolicitados - Capacidad;

    public CargaExcedidaException()
    {
    }

    public CargaExcedidaException(string message) : base(message)
    {
    }

    public CargaExcedidaException(string message, Exception innerException) : base(message, innerException)
    {
    }

    // El constructor "de verdad": recibe los datos y construye el mensaje él mismo,
    // para que todos los mensajes de este error sean iguales.
    public CargaExcedidaException(decimal kilosSolicitados, decimal cargaActual, decimal capacidad)
        : base($"No caben {kilosSolicitados} kg: carga actual {cargaActual} kg de {capacidad} kg " +
               $"(sobran {cargaActual + kilosSolicitados - capacidad} kg).")
    {
        KilosSolicitados = kilosSolicitados;
        CargaActual = cargaActual;
        Capacidad = capacidad;
    }
}
