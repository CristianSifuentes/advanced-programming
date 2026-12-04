using System.Collections.ObjectModel;

namespace AutoShop.Store;

public class RegistroInspeccion : IRegistroInspeccion
{
    private readonly List<string> _observaciones = new();

    // Encapsular una COLECCIÓN: exponer una vista de solo lectura, nunca la lista interna.
    //
    //   public List<string> Observaciones => _observaciones;            ❌ cualquiera hace .Clear()
    //   public IReadOnlyList<string> Observaciones => _observaciones;   ⚠️ el TIPO dice "solo lectura",
    //        pero el objeto sigue siendo la List: (List<string>)registro.Observaciones y a borrar.
    //   public IReadOnlyList<string> Observaciones => _vista;           ✅ el objeto es un envoltorio
    //        ReadOnlyCollection: no hay List detrás a la que hacer cast, y sus Add/Clear lanzan
    //        NotSupportedException.
    //
    // La vista es "en vivo": no copia los datos, mira la misma lista. Si se añade una observación,
    // la vista la muestra. Se crea una sola vez (en el constructor) para no reservar memoria en cada lectura.
    private readonly ReadOnlyCollection<string> _vista;

    public IReadOnlyList<string> Observaciones => _vista;

    public RegistroInspeccion()
    {
        _vista = _observaciones.AsReadOnly();
    }

    public string this[int index]
    {
        get => _observaciones[index];
        set => _observaciones[index] = value;
    }

    public int TotalObservaciones => _observaciones.Count;

    // Lección 16 · Soporte IMPLÍCITO de Index (^) y Range (..), C# 8.
    // No hay que escribir un indexador this[Index]: si el tipo tiene
    //   - una propiedad int Count (o Length)  y
    //   - un indexador this[int],
    // el compilador acepta registro[^1] y lo traduce a registro[registro.Count - 1].
    // Y si además tiene Slice(int inicio, int longitud), acepta registro[1..3] → registro.Slice(1, 2).
    public int Count => _observaciones.Count;

    public string[] Slice(int inicio, int longitud) => _observaciones.GetRange(inicio, longitud).ToArray();

    public void Agregar(string observacion)
    {
        if (string.IsNullOrWhiteSpace(observacion))
        {
            throw new ArgumentException("La observación no puede estar vacía.", nameof(observacion));
        }
        _observaciones.Add(observacion);
    }

    // Paso 4: params, reglas de resolución, coste del arreglo
    public void Agregar(params string[] observaciones)
    {
        Agregar(string.Join(", ", observaciones));
    }

    // int? en lugar del clásico -1: el tipo de retorno ya dice "puede no haber resultado".
    // List<T>.IndexOf devuelve -1 (un "valor mágico" que hay que recordar comprobar);
    // con int? el compilador obliga a tratar el null antes de usarlo como int (CS0266).
    public int? BuscarIndice(string texto)
    {
        for (int i = 0; i < _observaciones.Count; i++)
        {
            if (_observaciones[i].Contains(texto, StringComparison.OrdinalIgnoreCase))
            {
                return i;      // int se convierte solo en int? (conversión implícita)
            }
        }

        return null;           // "no encontrado", sin inventar un número
    }

}
