using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace AutoShop.Store.Colecciones;

// Lección 25 · El ejercicio de entrevista del artículo: "implementar Dequeue sobre un array".
// Es, simplificado, lo que hace Queue<T> por dentro: un BUFFER CIRCULAR.
//
//   _elementos:  [ _ , _ , A , B , C , _ ]
//                         ↑cabeza     ↑final        Count = 3
//
//   Enqueue → escribe en 'final' y avanza final.     O(1)
//   Dequeue → lee en 'cabeza' y avanza cabeza.       O(1)  ← nada se mueve de sitio
//   Al llegar al final del array, los índices dan la vuelta (% Length): por eso "circular".
//   Si se llena, se copia todo a un array del doble de tamaño (O(n), pero pocas veces: O(1) amortizado).
//
// La versión ingenua (List<T> y RemoveAt(0)) desplaza TODOS los elementos en cada Dequeue: O(n).
// El paso 4 de la lección mide la diferencia.
public sealed class ColaCircular<T> : IReadOnlyCollection<T>
{
    private T[] _elementos;
    private int _cabeza;   // índice del primero (el siguiente en salir)
    private int _final;    // índice donde se escribirá el siguiente que entre
    private int _version;  // cambia en cada modificación: así el foreach detecta cambios (como Queue<T>)

    public ColaCircular(int capacidadInicial = 4)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacidadInicial);
        _elementos = new T[capacidadInicial];
    }

    public int Count { get; private set; }

    public int Capacidad => _elementos.Length;

    // Para la lección: dónde está la cabeza en el array, para VER que da la vuelta.
    public int IndiceCabeza => _cabeza;

    public void Enqueue(T elemento)
    {
        if (Count == _elementos.Length)
        {
            Crecer();
        }

        _elementos[_final] = elemento;
        _final = (_final + 1) % _elementos.Length;
        Count++;
        _version++;
    }

    public T Dequeue() =>
        TryDequeue(out T? elemento)
            ? elemento
            : throw new InvalidOperationException("La cola está vacía.");   // mismo tipo de excepción que Queue<T>

    public bool TryDequeue([MaybeNullWhen(false)] out T elemento)
    {
        if (Count == 0)
        {
            elemento = default;
            return false;
        }

        elemento = _elementos[_cabeza];
        // Se borra la casilla: si T es una referencia, el GC ya puede liberar ese objeto.
        // (Sin esta línea el array lo mantendría vivo aunque ya no esté "en la cola": una fuga.)
        _elementos[_cabeza] = default!;
        _cabeza = (_cabeza + 1) % _elementos.Length;
        Count--;
        _version++;
        return true;
    }

    public bool TryPeek([MaybeNullWhen(false)] out T elemento)
    {
        elemento = Count == 0 ? default : _elementos[_cabeza];
        return Count > 0;
    }

    // Al crecer se "desenrolla" el círculo: el primero vuelve al índice 0 del array nuevo.
    private void Crecer()
    {
        T[] nuevo = new T[_elementos.Length * 2];
        for (int i = 0; i < Count; i++)
        {
            nuevo[i] = _elementos[(_cabeza + i) % _elementos.Length];
        }

        _elementos = nuevo;
        _cabeza = 0;
        _final = Count;
    }

    // Recorre SIN sacar, del primero al último. Si la cola cambia durante el recorrido, falla
    // (igual que Queue<T>): el iterador guarda la versión al empezar y la compara en cada paso.
    public IEnumerator<T> GetEnumerator()
    {
        int version = _version;
        for (int i = 0; i < Count; i++)
        {
            if (version != _version)
            {
                throw new InvalidOperationException("La cola se modificó durante el recorrido.");
            }

            yield return _elementos[(_cabeza + i) % _elementos.Length];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
