using System.Runtime.CompilerServices;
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
// Avanzado 07 · Asíncrono: OpenAsync, ExecuteReaderAsync, ReadAsync, ExecuteNonQueryAsync... Mientras MySQL responde,
// el hilo vuelve al pool. 'await using' libera la conexión y el lector también de forma asíncrona (DisposeAsync).
// El CancellationToken llega al driver: cancelar aborta la consulta en el servidor (KILL QUERY), no solo la espera.
// ============================================================================
public sealed class RepositorioVehiculosMySql(string cadenaConexion) : IRepositorioVehiculos
{
    private readonly string _cadenaConexion = !string.IsNullOrWhiteSpace(cadenaConexion)
        ? cadenaConexion
        : throw new ArgumentException("Falta la cadena de conexión.", nameof(cadenaConexion));

    private const string SelectVehiculo = """
        SELECT v.matricula, v.tipo, v.marca, v.modelo, v.velocidad_maxima, v.numero_ruedas, v.potencia_motor,
               v.tipo_combustible, v.traccion, v.cilindrada, v.capacidad_carga, v.numero_ejes, v.carga_actual,
               c.nif, c.nombre, c.email, c.idioma
        FROM vehiculos v
        LEFT JOIN clientes c ON c.nif = v.propietario_nif
        WHERE v.matricula = @matricula
        """;

    public async Task<VehiculoMotorizado?> BuscarAsync(string matricula, CancellationToken cancelacion = default)
    {
        if (!Matricula.TryParse(matricula, null, out Matricula clave))
        {
            return null;   // una matrícula inválida no puede estar: ni se pregunta a la base de datos
        }

        await using MySqlConnection conexion = await AbrirAsync(cancelacion);
        await using MySqlCommand comando = new(SelectVehiculo, conexion);
        comando.Parameters.AddWithValue("@matricula", clave.Valor);

        await using MySqlDataReader lector = await comando.ExecuteReaderAsync(cancelacion);
        return await lector.ReadAsync(cancelacion) ? MapeadorVehiculos.ADominio(LeerFila(lector)) : null;
    }

    public async Task GuardarInspeccionAsync(string matricula, bool aprobado, DateTimeOffset fecha, CancellationToken cancelacion = default)
    {
        Matricula clave = Matricula.Parse(matricula);
        await using MySqlConnection conexion = await AbrirAsync(cancelacion);
        await using MySqlCommand comando = new(
            "INSERT INTO inspecciones (matricula, aprobado, fecha) VALUES (@matricula, @aprobado, @fecha)",
            conexion);
        comando.Parameters.AddWithValue("@matricula", clave.Valor);
        comando.Parameters.AddWithValue("@aprobado", aprobado);
        comando.Parameters.AddWithValue("@fecha", fecha.UtcDateTime);   // la base de datos guarda UTC
        await comando.ExecuteNonQueryAsync(cancelacion);
    }

    // Alta o actualización del vehículo y de su propietario en una TRANSACCIÓN: o se guardan los dos, o ninguno.
    public async Task RegistrarAsync(string matricula, VehiculoMotorizado vehiculo, CancellationToken cancelacion = default)
    {
        FilaVehiculo fila = MapeadorVehiculos.AFila(Matricula.Parse(matricula), vehiculo);

        await using MySqlConnection conexion = await AbrirAsync(cancelacion);
        await using MySqlTransaction transaccion = await conexion.BeginTransactionAsync(cancelacion);

        if (fila.PropietarioNif is not null)
        {
            await using MySqlCommand cliente = new("""
                INSERT INTO clientes (nif, nombre, email, idioma) VALUES (@nif, @nombre, @email, @idioma)
                ON DUPLICATE KEY UPDATE nombre = VALUES(nombre), email = COALESCE(VALUES(email), email), idioma = VALUES(idioma)
                """, conexion, transaccion);
            cliente.Parameters.AddWithValue("@nif", fila.PropietarioNif);
            cliente.Parameters.AddWithValue("@nombre", fila.PropietarioNombre);
            cliente.Parameters.AddWithValue("@email", fila.PropietarioEmail);
            cliente.Parameters.AddWithValue("@idioma", fila.PropietarioIdioma);
            await cliente.ExecuteNonQueryAsync(cancelacion);
        }

        await using MySqlCommand comando = new("""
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
        await comando.ExecuteNonQueryAsync(cancelacion);

        await transaccion.CommitAsync(cancelacion);   // sin Commit, Dispose de la transacción hace Rollback
    }

    public async Task<IReadOnlyList<(DateTimeOffset Fecha, bool Aprobado)>> HistorialAsync(string matricula, CancellationToken cancelacion = default)
    {
        Matricula clave = Matricula.Parse(matricula);
        await using MySqlConnection conexion = await AbrirAsync(cancelacion);
        await using MySqlCommand comando = new(
            "SELECT fecha, aprobado FROM inspecciones WHERE matricula = @matricula ORDER BY fecha, id", conexion);
        comando.Parameters.AddWithValue("@matricula", clave.Valor);

        List<(DateTimeOffset, bool)> historial = [];
        await using MySqlDataReader lector = await comando.ExecuteReaderAsync(cancelacion);
        while (await lector.ReadAsync(cancelacion))
        {
            DateTime fechaUtc = DateTime.SpecifyKind(lector.GetDateTime(0), DateTimeKind.Utc);
            historial.Add((new DateTimeOffset(fechaUtc), lector.GetBoolean(1)));
        }

        return historial;
    }

    // Avanzado 12 · yield + async = IAsyncEnumerable: cada matrícula se entrega en cuanto llega del servidor, sin
    // esperar a tener la tabla entera en una lista. Quien la recorre con 'await foreach' procesa la primera mientras
    // las demás aún vienen por la red. Los 'await using' se liberan al terminar o al cortar el recorrido (break).
    // Ojo: mientras se recorre, la conexión está OCUPADA con este lector; si el que recorre necesita la base de
    // datos para cada elemento (ServicioInspeccion), abre otra conexión del pool.
    public async IAsyncEnumerable<string> MatriculasAsync([EnumeratorCancellation] CancellationToken cancelacion = default)
    {
        await using MySqlConnection conexion = await AbrirAsync(cancelacion);
        await using MySqlCommand comando = new("SELECT matricula FROM vehiculos ORDER BY matricula", conexion);
        await using MySqlDataReader lector = await comando.ExecuteReaderAsync(cancelacion);
        while (await lector.ReadAsync(cancelacion))
        {
            yield return lector.GetString(0);
        }
    }

    private async Task<MySqlConnection> AbrirAsync(CancellationToken cancelacion)
    {
        MySqlConnection conexion = new(_cadenaConexion);
        try
        {
            await conexion.OpenAsync(cancelacion);
            return conexion;
        }
        catch
        {
            await conexion.DisposeAsync();   // si no se pudo abrir, no se devuelve: hay que liberarla aquí
            throw;
        }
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
        LeerDecimal(lector, 4),
        lector.GetInt32(5),
        LeerDecimal(lector, 6),
        lector.GetString(7),
        lector.IsDBNull(8) ? null : lector.GetString(8),
        lector.IsDBNull(9) ? null : lector.GetInt32(9),
        lector.IsDBNull(10) ? null : LeerDecimal(lector, 10),
        lector.IsDBNull(11) ? null : lector.GetInt32(11),
        lector.IsDBNull(12) ? null : LeerDecimal(lector, 12),
        lector.IsDBNull(13) ? null : lector.GetString(13),
        lector.IsDBNull(14) ? null : lector.GetString(14),
        lector.IsDBNull(15) ? null : lector.GetString(15),
        lector.IsDBNull(16) ? null : lector.GetString(16));

    // Avanzado 10 · Fallo que encontraron los tests de integración (y ningún unitario podía ver):
    // un decimal de .NET guarda su ESCALA. Una columna DECIMAL(6, 1) devuelve 250 como 250.0m: es igual (==),
    // pero se imprime "250.0 km/h" en lugar de "250 km/h". Dividir por 1.000…0m quita los ceros sobrantes sin
    // cambiar el valor, y el dominio recibe el número tal como lo habría creado el código.
    private static decimal LeerDecimal(MySqlDataReader lector, int columna) =>
        lector.GetDecimal(columna) / 1.000000000000000000000000000000000m;
}
