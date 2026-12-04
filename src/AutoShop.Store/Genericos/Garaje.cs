using AutoShop.Store.Inspeccion;

namespace AutoShop.Store;

// Interfaz genérica COVARIANTE ('out'): T solo sale (se devuelve), nunca entra como parámetro.
// Gracias a eso, un IGarajeLectura<Moto> se puede usar donde se pide un IGarajeLectura<VehiculoMotorizado>:
// si de él solo SALEN motos, todo lo que sale es también un VehiculoMotorizado.
// (Igual que IEnumerable<out T>: un IEnumerable<Moto> vale como IEnumerable<Vehiculo>.)
public interface IGarajeLectura<out TVehiculo>
    where TVehiculo : VehiculoMotorizado
{
    int Ocupadas { get; }
    TVehiculo this[int plaza] { get; }
    IEnumerable<TVehiculo> Vehiculos { get; }
}

// Lección 15 · Clase genérica CON RESTRICCIÓN (where).
//
// where TVehiculo : VehiculoMotorizado
//   1. Solo se admiten tipos que hereden de VehiculoMotorizado: Garaje<string> da CS0311.
//   2. Dentro de la clase se pueden usar sus miembros: v.Arrancar(), v.MotorEncendido, v.Marca...
//      Sin la restricción, de un T solo se sabe que es un object.
//
// Ventaja frente a List<VehiculoMotorizado>: un Garaje<Moto> devuelve Moto, no hace falta cast,
// y no deja aparcar un Camion por error (error de compilación, no de ejecución).
public class Garaje<TVehiculo> : IGarajeLectura<TVehiculo>
    where TVehiculo : VehiculoMotorizado
{
    private readonly List<TVehiculo> _plazas = new();

    public string Nombre { get; }
    public int Capacidad { get; }
    public int Ocupadas => _plazas.Count;

    public TVehiculo this[int plaza] => _plazas[plaza];
    public IEnumerable<TVehiculo> Vehiculos => _plazas;

    public Garaje(string nombre, int capacidad)
    {
        Nombre = nombre;
        Capacidad = Validar.MayorQueCero(capacidad, nameof(capacidad));   // T = int
    }

    // Devuelve Resultado<TVehiculo>: la clase genérica del artículo, usada con el T de ESTA clase.
    public Resultado<TVehiculo> Aparcar(TVehiculo vehiculo)
    {
        if (_plazas.Count >= Capacidad)
        {
            return Resultado<TVehiculo>.Error($"{Nombre} está lleno ({Capacidad} plazas).");
        }

        if (vehiculo.MotorEncendido)   // ← miembro de VehiculoMotorizado: posible gracias al where
        {
            return Resultado<TVehiculo>.Error($"{vehiculo.Marca} {vehiculo.Modelo}: apaga el motor antes de aparcar.");
        }

        _plazas.Add(vehiculo);
        return vehiculo;   // lección 22: conversión implícita TVehiculo → Resultado<TVehiculo> (= Ok(vehiculo))
    }

    public void ArrancarTodos()
    {
        foreach (TVehiculo vehiculo in _plazas)
        {
            vehiculo.Arrancar();   // polimorfismo: cada uno su versión
        }
    }

    // MÉTODO GENÉRICO dentro de una clase genérica: TResultado es un SEGUNDO parámetro de tipo,
    // propio del método. Nombres descriptivos (TVehiculo, TResultado) porque hay más de uno.
    public List<TResultado> Listar<TResultado>(Func<TVehiculo, TResultado> seleccion)
    {
        List<TResultado> lista = new(_plazas.Count);
        foreach (TVehiculo vehiculo in _plazas)
        {
            lista.Add(seleccion(vehiculo));
        }
        return lista;
    }

    // Avanzado 04 · Pide una IRevision<TVehiculo>. Gracias a la contravarianza de IRevision<in T>, un Garaje<Moto>
    // acepta tanto una RevisionMoto (IRevision<Moto>) como una RevisionGeneral (IRevision<VehiculoMotorizado>).
    // Sin 'in' habría que escribir una RevisionGeneral para cada tipo de vehículo o recurrir a casts.
    public IReadOnlyList<(TVehiculo Vehiculo, IReadOnlyList<string> Defectos)> RevisarTodos(IRevision<TVehiculo> revision)
    {
        ArgumentNullException.ThrowIfNull(revision);
        return [.. _plazas.Select(v => (v, revision.Revisar(v)))];
    }

    // Si no encuentra nada, List<T>.Find devuelve default(T): null para una clase, 0 para un int...
    // Por eso el retorno es TVehiculo? (puede no haber resultado).
    public TVehiculo? BuscarPorMarca(string marca) =>
        _plazas.Find(v => v.Marca.Equals(marca, StringComparison.OrdinalIgnoreCase));
}
