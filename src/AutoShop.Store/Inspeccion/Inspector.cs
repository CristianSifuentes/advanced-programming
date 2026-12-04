namespace AutoShop.Store.Inspeccion;

// Avanzado 01 · Un DELEGADO MULTICAST: un solo valor ReglaInspeccion que contiene una lista de métodos.
//
//   _reglas += ReglasInspeccion.PresionBaja;   →  Delegate.Combine: un delegado NUEVO con un método más
//   _reglas -= ReglasInspeccion.PresionBaja;   →  Delegate.Remove:  un delegado NUEVO con uno menos
//
// Los delegados son INMUTABLES (como string): += no modifica el delegado, crea otro y reasigna el campo.
// Por eso quien tenga una copia anterior sigue viendo la lista vieja.
//
// La trampa de los multicast CON valor de retorno: _reglas(vehiculo) ejecuta TODOS los métodos, en orden,
// pero devuelve SOLO lo que devolvió el último. Los defectos de los demás se perderían. Para recoger
// todos los resultados se recorre la lista de invocación y se invoca cada delegado por separado.
public sealed class Inspector
{
    private ReglaInspeccion? _reglas;   // null = sin reglas (un delegado vacío no existe: es null)

    public Inspector()
    {
    }

    public Inspector(IEnumerable<ReglaInspeccion> reglas)
    {
        ArgumentNullException.ThrowIfNull(reglas);
        foreach (ReglaInspeccion regla in reglas)
        {
            Agregar(regla);
        }
    }

    // Avanzado 05 · GetInvocationList() crea un ARRAY nuevo en cada llamada. Para contar o recorrer basta con
    // Delegate.EnumerateInvocationList (.NET 9): un enumerador struct que recorre la lista interna sin copiarla.
    public int TotalReglas
    {
        get
        {
            int total = 0;
            foreach (ReglaInspeccion _ in Delegate.EnumerateInvocationList(_reglas))
            {
                total++;
            }
            return total;
        }
    }

    public void Agregar(ReglaInspeccion regla)
    {
        ArgumentNullException.ThrowIfNull(regla);
        _reglas += regla;
    }

    // -= quita la ÚLTIMA aparición de ese mismo método (y mismo Target). Si no estaba, no falla: no cambia nada.
    public bool Quitar(ReglaInspeccion regla)
    {
        int antes = TotalReglas;
        _reglas -= regla;
        return TotalReglas < antes;
    }

    // Lo que NO hay que hacer: invocar el multicast y quedarse con "el" resultado.
    public string? RevisarSoloUltima(VehiculoMotorizado vehiculo) => _reglas?.Invoke(vehiculo);

    public IReadOnlyList<string> Revisar(VehiculoMotorizado vehiculo)
    {
        ArgumentNullException.ThrowIfNull(vehiculo);
        if (_reglas is null)
        {
            return [];
        }

        List<string> defectos = [];
        foreach (ReglaInspeccion regla in Delegate.EnumerateInvocationList(_reglas))   // sin array ni Cast<T>()
        {
            if (regla(vehiculo) is { } defecto)
            {
                defectos.Add(defecto);
            }
        }

        return defectos;
    }
}

// Avanzado 05 · Versión original de Revisar, conservada para el benchmark: GetInvocationList() + Cast<T>().
public static class InspectorOriginal
{
    public static IReadOnlyList<string> Revisar(ReglaInspeccion? reglas, VehiculoMotorizado vehiculo)
    {
        if (reglas is null)
        {
            return [];
        }

        List<string> defectos = [];
        foreach (ReglaInspeccion regla in reglas.GetInvocationList().Cast<ReglaInspeccion>())
        {
            if (regla(vehiculo) is { } defecto)
            {
                defectos.Add(defecto);
            }
        }

        return defectos;
    }
}
