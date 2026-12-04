namespace AutoShop.Store;

// record: la alternativa CON NOMBRE a un tipo anónimo, para cuando el dato tiene que
// salir de un método o cruzar a otro ensamblado (AutoShop.App → AutoShop.Store).
//
// Conserva lo bueno del tipo anónimo:
// - Igualdad por valor (Equals y GetHashCode generados) y, además, == por valor.
// - Inmutable: las propiedades del constructor principal son { get; init; }.
// - ToString() con todas las propiedades y copias con 'with'.
// Y añade lo que le faltaba: es public, tiene nombre y el compilador lo comprueba en todas partes.
public sealed record ResumenVehiculo(string Tipo, string Marca, decimal Mph);
