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
//   export AUTOSHOP_MYSQL="Server=localhost;Port=3306;Database=autoshop;User ID=autoshop;Password=autoshop-dev"
// ============================================================================
public static class Avanzado06MySql
{
    public const string VariableConexion = "AUTOSHOP_MYSQL";

    public static Task EjecutarAsync()
    {
        string? cadena = Environment.GetEnvironmentVariable(VariableConexion);
        if (string.IsNullOrWhiteSpace(cadena))
        {
            Console.WriteLine($"Sin base de datos: define {VariableConexion} (ver docker-compose.yml) para ejecutar esta lección.");
            return Task.CompletedTask;
        }

        RepositorioVehiculosMySql repositorio = new(cadena);
        try
        {
            Paso1RegistrarYBuscar(repositorio);
            Paso2ElMismoServicioConOtroRepositorio(repositorio);
            Paso3InyeccionSql(cadena);
        }
        catch (MySqlException ex)
        {
            Console.WriteLine($"MySQL no responde ({ex.ErrorCode}): {ex.Message}. ¿Está arrancado 'docker compose up -d'?");
        }

        return Task.CompletedTask;
    }

    private static void Paso1RegistrarYBuscar(RepositorioVehiculosMySql repositorio)
    {
        Console.WriteLine("\n--- Paso 1: registrar y buscar ---");
        Camion camion = new("Volvo", "FH16", 120m, 750m, "Diésel", 20_000m, 3)
        {
            Propietario = new Cliente("12345678z", "Transportes Ruiz", "flota@example.com"),
        };
        camion.Cargar(8_500m);
        repositorio.Registrar("4321-xyz", camion);

        VehiculoMotorizado? leido = repositorio.Buscar("4321 XYZ");
        Console.WriteLine($"Leído de MySQL: {leido} · propietario: {leido?.Propietario}");
        Console.WriteLine($"¿Es otro objeto? {!ReferenceEquals(camion, leido)} (se reconstruye desde la fila, con sus reglas)");
        Console.WriteLine($"Matrícula que no existe: {repositorio.Buscar("0000 BBB")?.ToString() ?? "null"}");
    }

    private static void Paso2ElMismoServicioConOtroRepositorio(RepositorioVehiculosMySql repositorio)
    {
        Console.WriteLine("\n--- Paso 2: ServicioInspeccion no cambia ---");
        ServicioInspeccion servicio = new(repositorio, new NotificadorConsola(), TimeProvider.System);
        servicio.Inspeccionar("4321 XYZ", ["Luz de freno fundida"], "flota@example.com");

        foreach ((DateTimeOffset fecha, bool aprobado) in repositorio.Historial("4321 XYZ").TakeLast(3))
        {
            Console.WriteLine($"  {fecha:yyyy-MM-dd HH:mm:ss} UTC · {(aprobado ? "favorable" : "desfavorable")}");
        }
    }

    // Paso 3: por qué los parámetros. Con texto concatenado, el valor se convierte en parte del SQL.
    private static void Paso3InyeccionSql(string cadena)
    {
        Console.WriteLine("\n--- Paso 3: inyección SQL ---");
        const string Malicioso = "x' OR '1'='1";

        using MySqlConnection conexion = new(cadena);
        conexion.Open();

        using MySqlCommand concatenado = new($"SELECT COUNT(*) FROM vehiculos WHERE matricula = '{Malicioso}'", conexion);
        Console.WriteLine($"Concatenando: {concatenado.CommandText}\n  → {concatenado.ExecuteScalar()} filas (¡todas!)");

        using MySqlCommand conParametro = new("SELECT COUNT(*) FROM vehiculos WHERE matricula = @matricula", conexion);
        conParametro.Parameters.AddWithValue("@matricula", Malicioso);
        Console.WriteLine($"Con parámetro: {conParametro.ExecuteScalar()} filas (el valor es un dato, nunca código)");
    }

    private sealed class NotificadorConsola : INotificador
    {
        public void Enviar(string destinatario, string mensaje) => Console.WriteLine($"  [aviso a {destinatario}] {mensaje}");
    }
}
