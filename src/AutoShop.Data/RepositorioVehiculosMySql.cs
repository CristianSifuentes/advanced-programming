using AutoShop.Store;
using MySqlConnector;

namespace AutoShop.Data;

// ============================================================================
// Avanzado 06 · Conectar una base de datos MySQL con .NET.
// https://www.netmentor.es/entrada/conectar-basededatos-net-core
//
// La misma interfaz IRepositorioVehiculos de siempre (ServicioInspeccion no cambia ni una línea): ahora con
// una implementación que guarda en MySQL. Es ADO.NET "a mano" para ver cada pieza:
//   MySqlConnection  → la conexión. Se abre al usarla y se cierra con 'using' (vuelve al POOL, no se destruye).
//   MySqlCommand     → la consulta SQL, con PARÁMETROS (@matricula), nunca concatenando texto.
//   MySqlDataReader  → recorre las filas del resultado, hacia delante y de una en una.
//
// Matices respecto al artículo:
//   - Se usa MySqlConnector (MIT, comunidad) en lugar de MySql.Data (Oracle): implementa de verdad la API
//     asíncrona de ADO.NET (MySql.Data tuvo durante años métodos *Async que por dentro eran síncronos), y es
//     el que usan Pomelo.EntityFrameworkCore.MySql y Testcontainers. La API es la misma (DbConnection...).
//   - No se guarda una conexión abierta en un campo: se crea una por operación. Abrir es barato porque el
//     driver reutiliza conexiones físicas del pool; mantener una abierta no es seguro entre hilos.
//   - La cadena de conexión no se escribe en el código: llega por el constructor (y desde una variable de entorno).
//
// Lección 7 (asíncrono): estas operaciones bloquean el hilo mientras esperan a la red. Se cambiarán.
// ============================================================================
public sealed class RepositorioVehiculosMySql(string cadenaConexion) : IRepositorioVehiculos
{
    private readonly string _cadenaConexion = !string.IsNullOrWhiteSpace(cadenaConexion)
        ? cadenaConexion
        : throw new ArgumentException("Falta la cadena de conexión.", nameof(cadenaConexion));

    private const string SelectVehiculo = """
        SELECT v.matricula, v.tipo, v.marca, v.modelo, v.velocidad_maxima, v.numero_ruedas, v.potencia_motor,
               v.tipo_combustible, v.traccion, v.cilindrada, v.capacidad_carga, v.numero_ejes, v.carga_actual,
               c.nif, c.nombre, c.email
        FROM vehiculos v
        LEFT JOIN clientes c ON c.nif = v.propietario_nif
        WHERE v.matricula = @matricula
        """;

    public VehiculoMotorizado? Buscar(string matricula)
    {
        if (!Matricula.TryParse(matricula, null, out Matricula clave))
        {
            return null;   // una matrícula inválida no puede estar: ni se pregunta a la base de datos
        }

        using MySqlConnection conexion = new(_cadenaConexion);
        conexion.Open();
        using MySqlCommand comando = new(SelectVehiculo, conexion);
        comando.Parameters.AddWithValue("@matricula", clave.Valor);

        using MySqlDataReader lector = comando.ExecuteReader();
        return lector.Read() ? MapeadorVehiculos.ADominio(LeerFila(lector)) : null;
    }

    public void GuardarInspeccion(string matricula, bool aprobado, DateTimeOffset fecha)
    {
        Matricula clave = Matricula.Parse(matricula);
        using MySqlConnection conexion = new(_cadenaConexion);
        conexion.Open();
        using MySqlCommand comando = new(
            "INSERT INTO inspecciones (matricula, aprobado, fecha) VALUES (@matricula, @aprobado, @fecha)",
            conexion);
        comando.Parameters.AddWithValue("@matricula", clave.Valor);
        comando.Parameters.AddWithValue("@aprobado", aprobado);
        comando.Parameters.AddWithValue("@fecha", fecha.UtcDateTime);   // la base de datos guarda UTC
        comando.ExecuteNonQuery();
    }

    // Alta o actualización del vehículo y de su propietario en una TRANSACCIÓN: o se guardan los dos, o ninguno.
    public void Registrar(string matricula, VehiculoMotorizado vehiculo)
    {
        FilaVehiculo fila = MapeadorVehiculos.AFila(Matricula.Parse(matricula), vehiculo);

        using MySqlConnection conexion = new(_cadenaConexion);
        conexion.Open();
        using MySqlTransaction transaccion = conexion.BeginTransaction();

        if (fila.PropietarioNif is not null)
        {
            using MySqlCommand cliente = new("""
                INSERT INTO clientes (nif, nombre, email) VALUES (@nif, @nombre, @email)
                ON DUPLICATE KEY UPDATE nombre = VALUES(nombre), email = COALESCE(VALUES(email), email)
                """, conexion, transaccion);
            cliente.Parameters.AddWithValue("@nif", fila.PropietarioNif);
            cliente.Parameters.AddWithValue("@nombre", fila.PropietarioNombre);
            cliente.Parameters.AddWithValue("@email", fila.PropietarioEmail);
            cliente.ExecuteNonQuery();
        }

        using MySqlCommand comando = new("""
            INSERT INTO vehiculos (matricula, tipo, marca, modelo, velocidad_maxima, numero_ruedas, potencia_motor,
                                   tipo_combustible, traccion, cilindrada, capacidad_carga, numero_ejes, carga_actual, propietario_nif)
            VALUES (@matricula, @tipo, @marca, @modelo, @velocidad, @ruedas, @potencia,
                    @combustible, @traccion, @cilindrada, @capacidad, @ejes, @carga, @propietario)
            ON DUPLICATE KEY UPDATE tipo = VALUES(tipo), marca = VALUES(marca), modelo = VALUES(modelo),
                velocidad_maxima = VALUES(velocidad_maxima), numero_ruedas = VALUES(numero_ruedas),
                potencia_motor = VALUES(potencia_motor), tipo_combustible = VALUES(tipo_combustible),
                traccion = VALUES(traccion), cilindrada = VALUES(cilindrada), capacidad_carga = VALUES(capacidad_carga),
                numero_ejes = VALUES(numero_ejes), carga_actual = VALUES(carga_actual), propietario_nif = VALUES(propietario_nif)
            """, conexion, transaccion);
        AgregarParametros(comando, fila);
        comando.ExecuteNonQuery();

        transaccion.Commit();   // sin Commit, Dispose de la transacción hace Rollback
    }

    public IReadOnlyList<(DateTimeOffset Fecha, bool Aprobado)> Historial(string matricula)
    {
        Matricula clave = Matricula.Parse(matricula);
        using MySqlConnection conexion = new(_cadenaConexion);
        conexion.Open();
        using MySqlCommand comando = new(
            "SELECT fecha, aprobado FROM inspecciones WHERE matricula = @matricula ORDER BY fecha, id", conexion);
        comando.Parameters.AddWithValue("@matricula", clave.Valor);

        List<(DateTimeOffset, bool)> historial = [];
        using MySqlDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            DateTime fechaUtc = DateTime.SpecifyKind(lector.GetDateTime(0), DateTimeKind.Utc);
            historial.Add((new DateTimeOffset(fechaUtc), lector.GetBoolean(1)));
        }

        return historial;
    }

    private static void AgregarParametros(MySqlCommand comando, FilaVehiculo fila)
    {
        comando.Parameters.AddWithValue("@matricula", fila.Matricula);
        comando.Parameters.AddWithValue("@tipo", fila.Tipo);
        comando.Parameters.AddWithValue("@marca", fila.Marca);
        comando.Parameters.AddWithValue("@modelo", fila.Modelo);
        comando.Parameters.AddWithValue("@velocidad", fila.VelocidadMaxima);
        comando.Parameters.AddWithValue("@ruedas", fila.NumeroRuedas);
        comando.Parameters.AddWithValue("@potencia", fila.PotenciaMotor);
        comando.Parameters.AddWithValue("@combustible", fila.TipoCombustible);
        comando.Parameters.AddWithValue("@traccion", fila.Traccion);
        comando.Parameters.AddWithValue("@cilindrada", fila.Cilindrada);
        comando.Parameters.AddWithValue("@capacidad", fila.CapacidadCarga);
        comando.Parameters.AddWithValue("@ejes", fila.NumeroEjes);
        comando.Parameters.AddWithValue("@carga", fila.CargaActual);
        comando.Parameters.AddWithValue("@propietario", fila.PropietarioNif);
    }

    // Lectura por POSICIÓN y con el tipo exacto (GetDecimal, GetInt32...): sin boxing ni búsquedas por nombre.
    // IsDBNull antes de leer una columna que admite NULL: GetString sobre un NULL lanza.
    private static FilaVehiculo LeerFila(MySqlDataReader lector) => new(
        lector.GetString(0),
        lector.GetString(1),
        lector.GetString(2),
        lector.GetString(3),
        lector.GetDecimal(4),
        lector.GetInt32(5),
        lector.GetDecimal(6),
        lector.GetString(7),
        lector.IsDBNull(8) ? null : lector.GetString(8),
        lector.IsDBNull(9) ? null : lector.GetInt32(9),
        lector.IsDBNull(10) ? null : lector.GetDecimal(10),
        lector.IsDBNull(11) ? null : lector.GetInt32(11),
        lector.IsDBNull(12) ? null : lector.GetDecimal(12),
        lector.IsDBNull(13) ? null : lector.GetString(13),
        lector.IsDBNull(14) ? null : lector.GetString(14),
        lector.IsDBNull(15) ? null : lector.GetString(15));
}
