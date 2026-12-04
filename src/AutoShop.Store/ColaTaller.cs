using System.Diagnostics.CodeAnalysis;
using AutoShop.Store.Eventos;

namespace AutoShop.Store;

// Lección 25 · Una COLA del dominio: los vehículos que esperan turno en el taller.
// El orden de llegada es el orden de atención (FIFO: first in, first out). Nadie se cuela.
//
// Encapsula un Queue<T> en vez de exponerlo: así la cola solo se usa como cola
// (no hay forma de sacar uno del medio) y se añaden las reglas del taller (capacidad, sin duplicados).
//
// Lección 35 · Constructor primario. Los inicializadores se ejecutan en el ORDEN en que están escritos:
// primero se valida PlazasDeEspera y luego se crea la cola con esa capacidad ya validada.
public sealed class ColaTaller(int plazasDeEspera)
{
    public int PlazasDeEspera { get; } = Validar.MayorQueCero(plazasDeEspera, nameof(plazasDeEspera));

    // Capacidad inicial: el array interno ya nace con el tamaño máximo y nunca tendrá que crecer.
    // Se usa el PARÁMETRO: un inicializador no puede leer otra propiedad de instancia (CS0236). Como el
    // inicializador de arriba se ejecuta antes y lanza si no es válido, aquí siempre llega un valor correcto.
    // Usar un parámetro solo en inicializadores no lo "captura": no se guarda en ningún campo oculto.
    private readonly Queue<VehiculoMotorizado> _espera = new(plazasDeEspera);

    // ------------------------------------------------------------------------
    // Avanzado 02 · EVENTOS: la cola AVISA de lo que pasa y no sabe quién escucha.
    // Antes, quien quisiera enterarse de una llegada tenía que preguntar (EnEspera, VerCola) o la cola tendría
    // que conocer a todos los interesados (la pantalla de turnos, el avisador por SMS...). Ahora cada interesado
    // se SUSCRIBE con += y la cola solo dispara el evento.
    //
    // 'event' delante de un delegado restringe lo que se puede hacer DESDE FUERA de la clase:
    //   cola.VehiculoLlegado += manejador;   ✅     cola.VehiculoLlegado -= manejador;   ✅
    //   cola.VehiculoLlegado = null;         ❌ CS0079 (borraría a todos los demás suscriptores)
    //   cola.VehiculoLlegado(cola, args);    ❌ CS0079 (solo la cola decide cuándo ha pasado algo)
    // Con un campo público 'public EventHandler<...>? VehiculoLlegado;' las dos últimas compilarían.
    // ------------------------------------------------------------------------
    public event EventHandler<VehiculoEnColaEventArgs>? VehiculoLlegado;

    public event EventHandler<VehiculoEnColaEventArgs>? VehiculoAtendido;

    // Evento con accesores PROPIOS (add / remove), como una propiedad con get / set.
    // Un evento normal ("field-like") ya hace += de forma segura entre hilos; aquí se escribe a mano para
    // añadir una regla: el mismo manejador no se suscribe dos veces (con un evento normal se ejecutaría dos veces).
    private EventHandler<ColaLlenaEventArgs>? _colaLlena;
    private readonly Lock _candadoColaLlena = new();

    public event EventHandler<ColaLlenaEventArgs>? ColaLlena
    {
        add
        {
            lock (_candadoColaLlena)
            {
                if (value is not null && _colaLlena?.GetInvocationList().Contains(value) != true)
                {
                    _colaLlena += value;
                }
            }
        }
        remove
        {
            lock (_candadoColaLlena)
            {
                _colaLlena -= value;
            }
        }
    }

    public int EnEspera => _espera.Count;

    public bool HayCola => _espera.Count > 0;

    // Enqueue: entra por el FINAL.
    public Resultado<int> Llegar(VehiculoMotorizado vehiculo)
    {
        ArgumentNullException.ThrowIfNull(vehiculo);
        if (_espera.Count >= PlazasDeEspera)
        {
            _colaLlena?.Invoke(this, new ColaLlenaEventArgs(vehiculo, PlazasDeEspera));
            return Resultado<int>.Error($"No caben más vehículos en espera ({PlazasDeEspera}).");
        }

        // Contains recorre la cola entera (O(n)): bien para unas pocas plazas, no para miles.
        if (_espera.Contains(vehiculo))
        {
            return Resultado<int>.Error($"{vehiculo.Marca} {vehiculo.Modelo} ya está en la cola.");
        }

        _espera.Enqueue(vehiculo);

        // ?.Invoke: si nadie se ha suscrito, el evento es null y no se llama a nada.
        // Además lee el delegado UNA vez: si otro hilo se desuscribe justo entre la comprobación y la llamada,
        // no hay NullReferenceException (antes de C# 6 había que copiarlo a mano en una variable local).
        VehiculoLlegado?.Invoke(this, new VehiculoEnColaEventArgs(vehiculo, _espera.Count));
        return _espera.Count;   // posición en la cola (conversión implícita a Resultado<int>, lección 22)
    }

    // TryPeek: mirar quién va primero SIN sacarlo.
    public bool TryVerSiguiente([NotNullWhen(true)] out VehiculoMotorizado? siguiente) => _espera.TryPeek(out siguiente);

    // TryDequeue: sacar al primero. Con Dequeue() a secas, una cola vacía lanzaría InvalidOperationException.
    public bool TryAtenderSiguiente([NotNullWhen(true)] out VehiculoMotorizado? atendido)
    {
        if (!_espera.TryDequeue(out atendido))
        {
            return false;
        }

        atendido.Inspeccionar();
        VehiculoAtendido?.Invoke(this, new VehiculoEnColaEventArgs(atendido, 0));
        return true;
    }

    // Copia en orden de llegada (ToArray recorre de la cabeza al final). La cola no cambia.
    public IReadOnlyList<VehiculoMotorizado> VerCola() => _espera.ToArray();
}
