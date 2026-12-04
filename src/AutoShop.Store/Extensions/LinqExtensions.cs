namespace AutoShop.Store.Extensions;

// Lección 19 · Operadores LINQ propios.
// Where, Select, OrderBy... son MÉTODOS DE EXTENSIÓN (lección 9) sobre IEnumerable<T> que reciben
// delegados (Func<T, bool>...). Escribir uno propio muestra cómo funcionan por dentro.
public static class LinqExtensions
{
    // El "Filtro" del artículo, con yield return.
    //
    // Un método con yield NO se ejecuta al llamarlo. El compilador lo convierte en una clase oculta
    // (una "máquina de estados") que implementa IEnumerable<T> e IEnumerator<T>:
    //   - llamar a Filtro(...)      → solo crea ese objeto; no lee ni un elemento (ejecución DIFERIDA)
    //   - cada MoveNext() del foreach → ejecuta el cuerpo hasta el siguiente yield return y se PAUSA ahí
    // Por eso un filtro encadenado no crea listas intermedias: los elementos pasan de uno en uno.
    public static IEnumerable<T> Filtro<T>(this IEnumerable<T> origen, Func<T, bool> predicado)
    {
        // Validación en un método NO iterador: si estuviera dentro del bloque con yield, el error
        // solo saltaría al empezar a recorrer, lejos de la llamada que lo causó.
        ArgumentNullException.ThrowIfNull(origen);
        ArgumentNullException.ThrowIfNull(predicado);
        return Iterar(origen, predicado);

        static IEnumerable<T> Iterar(IEnumerable<T> origen, Func<T, bool> predicado)
        {
            foreach (T elemento in origen)
            {
                if (predicado(elemento))
                {
                    yield return elemento;
                }
            }
        }
    }

    // La versión "ansiosa" (eager) del artículo, para comparar: recorre TODO al llamarla y
    // devuelve una lista nueva. Funciona, pero pierde la ejecución diferida.
    public static IEnumerable<T> FiltroAnsioso<T>(this IEnumerable<T> origen, Func<T, bool> predicado)
    {
        List<T> resultado = new();
        foreach (T elemento in origen)
        {
            if (predicado(elemento))
            {
                resultado.Add(elemento);
            }
        }
        return resultado;
    }

    // Un operador del dominio: vehículos cuya velocidad máxima supera la del límite dado,
    // ordenados de más a menos rápido. Combina operadores existentes y se lee como una frase.
    public static IEnumerable<TVehiculo> MasRapidosQue<TVehiculo>(this IEnumerable<TVehiculo> flota, decimal kmh)
        where TVehiculo : Vehiculo =>
        flota.Where(v => v.VelocidadMaxima > kmh)
             .OrderByDescending(v => v.VelocidadMaxima);
}
