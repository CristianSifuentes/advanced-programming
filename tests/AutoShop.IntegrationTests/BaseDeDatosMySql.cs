using DotNet.Testcontainers.Containers;
using MySqlConnector;
using Testcontainers.MySql;

namespace AutoShop.IntegrationTests;

// ============================================================================
// Avanzado 10 · Una base de datos MySQL DE VERDAD para los tests, en Docker.
// https://www.netmentor.es/entrada/test-integracion
//
// Testcontainers arranca un contenedor desde el propio test (no hace falta 'docker compose up' antes), con un
// puerto libre al azar (dos ejecuciones a la vez no chocan) y lo destruye al terminar. Si el proceso muere a
// medias, un contenedor vigilante ("Ryuk") lo borra igualmente: no quedan bases de datos huérfanas.
//
// Ciclo de vida:
//   - UN contenedor para todos los tests de la colección (ICollectionFixture): arrancar MySQL tarda segundos.
//   - Cada test empieza con las tablas VACÍAS (LimpiarAsync): ningún test depende del orden ni de lo que dejó otro.
//
// Matices respecto al artículo:
//   - El artículo levanta la base de datos con docker-compose antes de lanzar los tests. Funciona, pero el test
//     depende de algo que alguien tiene que acordarse de arrancar, y el puerto es fijo. Con Testcontainers el
//     test es autosuficiente: 'dotnet test' y listo, en local y en CI (solo hace falta Docker).
//   - Se fija la versión exacta de la imagen (mysql:8.4), la misma que docker-compose.yml: con 'latest' un test
//     podría empezar a fallar un día sin que nadie haya cambiado nada.
//   - El esquema es database/schema.sql, el mismo fichero que usa docker-compose: lo que se prueba es lo real.
// ============================================================================
public sealed class BaseDeDatosMySql : IAsyncLifetime
{
    public const string Imagen = "mysql:8.4";

    private readonly MySqlContainer _contenedor = new MySqlBuilder(Imagen)
        .WithDatabase("autoshop")
        .WithUsername("autoshop")
        .WithPassword("autoshop-tests")
        .Build();

    public string CadenaConexion => _contenedor.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _contenedor.StartAsync();

        string esquema = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "schema.sql"));
        ExecResult resultado = await _contenedor.ExecScriptAsync(esquema);   // el cliente mysql DENTRO del contenedor
        if (resultado.ExitCode != 0)
        {
            throw new InvalidOperationException($"No se pudo crear el esquema: {resultado.Stderr}");
        }
    }

    public Task DisposeAsync() => _contenedor.DisposeAsync().AsTask();

    // Hijos antes que padres, por las claves ajenas. DELETE (no TRUNCATE): TRUNCATE no se permite en una tabla
    // a la que apunta una clave ajena, y con tan pocas filas la diferencia de velocidad no importa.
    public async Task LimpiarAsync()
    {
        await using MySqlConnection conexion = new(CadenaConexion);
        await conexion.OpenAsync();
        await using MySqlCommand comando = new("DELETE FROM inspecciones; DELETE FROM vehiculos; DELETE FROM clientes;", conexion);
        await comando.ExecuteNonQueryAsync();
    }

    // Para comprobar qué hay en la base de datos SIN pasar por el repositorio que se está probando.
    public async Task<long> ContarAsync(string tabla)
    {
        await using MySqlConnection conexion = new(CadenaConexion);
        await conexion.OpenAsync();
        await using MySqlCommand comando = new($"SELECT COUNT(*) FROM {tabla}", conexion);   // 'tabla' viene del test, no del usuario
        return Convert.ToInt64(await comando.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }
}

// Todos los tests marcados [Collection(ColeccionMySql.Nombre)] comparten UNA instancia de BaseDeDatosMySql y se
// ejecutan uno detrás de otro (xUnit paraleliza entre colecciones, no dentro de una): no se pisan las tablas.
[CollectionDefinition(Nombre)]
public sealed class ColeccionMySql : ICollectionFixture<BaseDeDatosMySql>
{
    public const string Nombre = "MySQL en Docker";
}

// Base de las clases de test: limpia las tablas antes de CADA test.
public abstract class TestConMySql(BaseDeDatosMySql baseDeDatos) : IAsyncLifetime
{
    protected BaseDeDatosMySql BaseDeDatos { get; } = baseDeDatos;

    public Task InitializeAsync() => BaseDeDatos.LimpiarAsync();

    public Task DisposeAsync() => Task.CompletedTask;
}
