namespace AutoShop.Store.Extensions;

// Lección 33 · Un bloque 'extension' GENÉRICO, con restricción (como en el artículo con INumber<T>).
// Todo lo que hay dentro comparte el receptor 'flota' y el parámetro de tipo TVehiculo.
// Antes, cada método repetía '<TVehiculo>(this IEnumerable<TVehiculo> flota) where TVehiculo : Vehiculo'.
public static class FlotaExtensions
{
    extension<TVehiculo>(IEnumerable<TVehiculo> flota)
        where TVehiculo : Vehiculo
    {
        public bool EstaVacia => !flota.Any();

        public decimal VelocidadMaximaMedia => flota.Any() ? flota.Average(v => v.VelocidadMaxima) : 0m;

        // Devuelve TVehiculo, no Vehiculo: de una flota de motos salen motos (sin cast).
        public IEnumerable<TVehiculo> DeLaMarca(string marca) =>
            flota.Where(v => v.Marca.Equals(marca, StringComparison.OrdinalIgnoreCase));
    }

    // Bloque solo para flotas motorizadas: otra restricción, otro bloque.
    extension<TVehiculo>(IEnumerable<TVehiculo> flota)
        where TVehiculo : VehiculoMotorizado
    {
        public decimal PotenciaTotal => flota.Sum(v => v.PotenciaMotor);

        public int Encendidos => flota.Count(v => v.MotorEncendido);
    }
}
