using AutoShop.Store;
using AutoShop.Store.Inspeccion;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 04 · Covarianza y contravarianza
// https://www.netmentor.es/entrada/covariance-contravariance-csharp
//
// La pregunta: si Moto es un VehiculoMotorizado, ¿un X<Moto> es un X<VehiculoMotorizado>? Depende de X:
//   covariante     (out T)  X<Moto> → X<VehiculoMotorizado>    IEnumerable<out T>, IGarajeLectura<out T>, Func<out TResult>
//   contravariante (in T)   X<VehiculoMotorizado> → X<Moto>    IComparer<in T>, IRevision<in T>, Action<in T>
//   invariante              ni lo uno ni lo otro                List<T>, Dictionary<K, V>, Resultado<T>
//
// Solo pueden ser variantes las INTERFACES y los DELEGADOS genéricos, y solo con tipos por referencia
// (un IEnumerable<int> no es un IEnumerable<object>: int necesitaría boxing).
//
// En el proyecto:
//   IGarajeLectura<out T>       (intermedio) un garaje de motos se lee como garaje de vehículos
//   IRevision<in T>             una RevisionGeneral sirve para un Garaje<Moto>
//   ComparadorPorPotencia       IComparer<VehiculoMotorizado> que ordena una List<Moto>
//
// Matiz respecto al artículo: los arrays son covariantes desde .NET 1 (antes de que existieran los genéricos)
// y esa covarianza NO es segura: se comprueba en ejecución (paso 4).
// ============================================================================
public static class Avanzado04Varianza
{
    public static Task EjecutarAsync()
    {
        Paso1Covarianza();
        Paso2Contravarianza();
        Paso3Delegados();
        Paso4ArraysCovariantes();
        Paso5RetornosCovariantes();
        return Task.CompletedTask;
    }

    private static Moto Ducati() => new("Ducati", "Monster", 250m, 2, 111m, "Gasolina", 937);

    private static Moto Vespa() => new("Vespa", "Primavera", 90m, 2, 4m, "Gasolina", 50);

    private static void Paso1Covarianza()
    {
        Console.WriteLine("\n--- Paso 1: covarianza (out) ---");
        IEnumerable<Moto> motos = [Ducati(), Vespa()];
        IEnumerable<VehiculoMotorizado> vehiculos = motos;   // ✅ IEnumerable<out T>
        Console.WriteLine($"IEnumerable<Moto> como IEnumerable<VehiculoMotorizado>: {vehiculos.Count()} vehículos");

        List<Moto> lista = [Ducati()];
        // List<VehiculoMotorizado> otra = lista;            // ❌ CS0029: si compilara, otra.Add(camion) metería un camión entre las motos
        IReadOnlyList<VehiculoMotorizado> soloLectura = lista;   // ✅ IReadOnlyList<out T>: sin Add, no hay riesgo
        Console.WriteLine($"List<Moto> como IReadOnlyList<VehiculoMotorizado>: {soloLectura[0].Marca}");
    }

    private static void Paso2Contravarianza()
    {
        Console.WriteLine("\n--- Paso 2: contravarianza (in) ---");
        Garaje<Moto> garaje = new("Motos", 5);
        Moto suspendida = Vespa();
        suspendida.Evaluar(false, "Frenos");
        garaje.Aparcar(Ducati());
        garaje.Aparcar(suspendida);

        IRevision<VehiculoMotorizado> general = new RevisionGeneral(new Inspector(ReglasInspeccion.Basicas));
        IRevision<Moto> paraMotos = general;   // ✅ lo que revisa vehículos, revisa motos
        foreach (IRevision<Moto> revision in new[] { paraMotos, new RevisionMoto() })
        {
            foreach ((Moto moto, IReadOnlyList<string> defectos) in garaje.RevisarTodos(revision))
            {
                Console.WriteLine($"  {revision.Nombre} · {moto.Marca}: {(defectos.Count == 0 ? "sin defectos" : string.Join("; ", defectos))}");
            }
        }

        List<Moto> motos = [Ducati(), Vespa()];
        motos.Sort(ComparadorPorPotencia.Instancia);   // Sort pide IComparer<Moto>; se le da IComparer<VehiculoMotorizado>
        Console.WriteLine($"Motos por potencia: {string.Join(", ", motos.Select(m => $"{m.Marca} ({m.PotenciaMotor} hp)"))}");
    }

    private static void Paso3Delegados()
    {
        Console.WriteLine("\n--- Paso 3: varianza en delegados ---");
        Func<Moto> fabricaMotos = Ducati;
        Func<VehiculoMotorizado> fabricaVehiculos = fabricaMotos;   // Func<out TResult>: covariante
        Action<VehiculoMotorizado> apagar = v => v.Apagar();
        Action<Moto> apagarMoto = apagar;                           // Action<in T>: contravariante

        Moto moto = fabricaMotos();
        moto.Arrancar();
        apagarMoto(moto);
        Console.WriteLine($"Func<Moto> → Func<VehiculoMotorizado>: {fabricaVehiculos().Marca} · motor encendido tras apagarMoto: {moto.MotorEncendido}");

        // Varianza de METHOD GROUPS (existe desde C# 2, sin 'in'/'out'): un método que recibe VehiculoMotorizado
        // encaja en un delegado que pasa Moto. Por eso ReglaInspeccion acepta métodos con parámetros más generales.
        Func<Moto, string> describir = DescribirCualquiera;
        Console.WriteLine($"Method group con parámetro más general: {describir(moto)}");
    }

    private static string DescribirCualquiera(Vehiculo vehiculo) => vehiculo.MostrarInformacion();

    private static void Paso4ArraysCovariantes()
    {
        Console.WriteLine("\n--- Paso 4: la covarianza insegura de los arrays ---");
        Moto[] motos = new Moto[2];
        VehiculoMotorizado[] vehiculos = motos;   // compila: los arrays son covariantes
        try
        {
            vehiculos[0] = new Coche();           // compila... y falla al ejecutar: el array real es de Moto
        }
        catch (ArrayTypeMismatchException ex)
        {
            Console.WriteLine($"{ex.GetType().Name}: {ex.Message}");
        }
        // Cada escritura en un array de referencias tiene un coste extra: el CLR comprueba el tipo real.
    }

    // C# 9: un override puede devolver un tipo MÁS DERIVADO que el método base (covarianza de retorno).
    private static void Paso5RetornosCovariantes()
    {
        Console.WriteLine("\n--- Paso 5: retornos covariantes (C# 9) ---");
        FabricaDeMotos fabrica = new();
        Moto moto = fabrica.Crear();   // sin cast: el override devuelve Moto
        FabricaDeVehiculos comoBase = fabrica;
        Console.WriteLine($"fabrica.Crear() es {moto.GetType().Name}; a través de la base: {comoBase.Crear().Tipo}");
    }

    private abstract class FabricaDeVehiculos
    {
        public abstract VehiculoMotorizado Crear();
    }

    private sealed class FabricaDeMotos : FabricaDeVehiculos
    {
        public override Moto Crear() => Ducati();
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 04)
// ============================================================================

// --- 1 · CS1961: un parámetro 'in' no puede aparecer como retorno ---
// public interface IRevisionMala<in T> { T Ultimo(); }

// --- 2 · CS1961: un parámetro 'out' no puede aparecer como parámetro de entrada ---
// public interface IGarajeMalo<out T> { void Aparcar(T vehiculo); }

// --- 3 · CS1960: 'in' y 'out' solo en interfaces y delegados ---
// public class GarajeVariante<out T> { }

// --- 4 · CS0029: IRevision<Moto> no se convierte en IRevision<VehiculoMotorizado> (dirección contraria) ---
// IRevision<VehiculoMotorizado> r = new RevisionMoto();
// Si compilara, r.Revisar(camion) llegaría a un método que solo sabe de motos.

// --- 5 · CS0266: sin varianza para tipos por valor ---
// IEnumerable<object> numeros = new List<int>();
