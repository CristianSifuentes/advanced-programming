using AutoShop.Data;
using AutoShop.Store;
using MySqlConnector;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 06 · Conectar una base de datos MySQL con .NET
// https://www.netmentor.es/entrada/conectar-basededatos-net-core
//
// En el proyecto:
//   database/schema.sql                 tablas clientes, vehiculos (toda la jerarquía) e inspecciones
//   docker-compose.yml                  MySQL 8.4 local que carga el esquema al arrancar
//   AutoShop.Data                       proyecto nuevo: el dominio (AutoShop.Store) no sabe nada de MySQL
//     FilaVehiculo / MapeadorVehiculos  fila de la tabla ↔ objeto del dominio (se prueba sin base de datos)
//     RepositorioVehiculosMySql         IRepositorioVehiculos con ADO.NET + MySqlConnector
//
// Para ejecutar esta lección (si no, se salta con instrucciones):
//   docker compose up -d
//   export AUTOSHOP_MYSQL="Server=localhost;Port=3306;Database=autoshop;User ID=autoshop_app;Password=autoshop-app-dev"
// ============================================================================
public static class Avanzado06MySql
{
    public const string VariableConexion = "AUTOSHOP_MYSQL";

    public static async Task EjecutarAsync()
    {
        string? cadena = Environment.GetEnvironmentVariable(VariableConexion);
        if (string.IsNullOrWhiteSpace(cadena))
        {
            Console.WriteLine($"Sin base de datos: define {VariableConexion} (ver docker-compose.yml) para ejecutar esta lección.");
            return;
        }

        RepositorioVehiculosMySql repositorio = new(cadena);
        try
        {
            await Paso1RegistrarYBuscar(repositorio);
            await Paso2ElMismoServicioConOtroRepositorio(repositorio);
            await Paso3InyeccionSql(cadena);
        }
        catch (MySqlException ex)
        {
            Console.WriteLine($"MySQL no responde ({ex.ErrorCode}): {ex.Message}. ¿Está arrancado 'docker compose up -d'?");
        }
    }

    private static async Task Paso1RegistrarYBuscar(RepositorioVehiculosMySql repositorio)
    {
        Console.WriteLine("\n--- Paso 1: registrar y buscar ---");
        Camion camion = new("Volvo", "FH16", 120m, 750m, "Diésel", 20_000m, 3)
        {
            Propietario = new Cliente("12345678z", "Transportes Ruiz", "flota@example.com"),
        };
        camion.Cargar(8_500m);
        await repositorio.RegistrarAsync("4321-xyz", camion);

        VehiculoMotorizado? leido = await repositorio.BuscarAsync("4321 XYZ");
        Console.WriteLine($"Leído de MySQL: {leido} · propietario: {leido?.Propietario}");
        Console.WriteLine($"¿Es otro objeto? {!ReferenceEquals(camion, leido)} (se reconstruye desde la fila, con sus reglas)");
        Console.WriteLine($"Matrícula que no existe: {(await repositorio.BuscarAsync("0000 BBB"))?.ToString() ?? "null"}");
    }

    private static async Task Paso2ElMismoServicioConOtroRepositorio(RepositorioVehiculosMySql repositorio)
    {
        Console.WriteLine("\n--- Paso 2: ServicioInspeccion no cambia ---");
        ServicioInspeccion servicio = new(repositorio, new NotificadorConsola(), TimeProvider.System);
        await servicio.InspeccionarAsync("4321 XYZ", ["Luz de freno fundida"], "flota@example.com");

        foreach ((DateTimeOffset fecha, bool aprobado) in (await repositorio.HistorialAsync("4321 XYZ")).TakeLast(3))
        {
            Console.WriteLine($"  {fecha:yyyy-MM-dd HH:mm:ss} UTC · {(aprobado ? "favorable" : "desfavorable")}");
        }
    }

    // Paso 3: por qué los parámetros. Con texto concatenado, el valor se convierte en parte del SQL.
    private static async Task Paso3InyeccionSql(string cadena)
    {
        Console.WriteLine("\n--- Paso 3: inyección SQL ---");
        const string Malicioso = "x' OR '1'='1";

        await using MySqlConnection conexion = new(cadena);
        await conexion.OpenAsync();

        await using MySqlCommand concatenado = new($"SELECT COUNT(*) FROM vehiculos WHERE matricula = '{Malicioso}'", conexion);
        Console.WriteLine($"Concatenando: {concatenado.CommandText}\n  → {await concatenado.ExecuteScalarAsync()} filas (¡todas!)");

        await using MySqlCommand conParametro = new("SELECT COUNT(*) FROM vehiculos WHERE matricula = @matricula", conexion);
        conParametro.Parameters.AddWithValue("@matricula", Malicioso);
        Console.WriteLine($"Con parámetro: {await conParametro.ExecuteScalarAsync()} filas (el valor es un dato, nunca código)");
    }

    private sealed class NotificadorConsola : INotificador
    {
        public Task EnviarAsync(string destinatario, string mensaje, CancellationToken cancelacion = default)
        {
            Console.WriteLine($"  [aviso a {destinatario}] {mensaje}");
            return Task.CompletedTask;
        }
    }
}
