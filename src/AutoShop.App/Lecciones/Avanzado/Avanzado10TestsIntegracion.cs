using System.Globalization;

namespace AutoShop.App.Lecciones.Avanzado;

// ============================================================================
// Avanzado 10 · Tests de integración con Docker
// https://www.netmentor.es/entrada/test-integracion
//
// Un test unitario prueba una pieza aislada, con dobles en lugar de sus dependencias. Un test de INTEGRACIÓN
// prueba varias piezas juntas con sus dependencias reales: aquí, el repositorio con un MySQL de verdad.
//
// En el proyecto:
//   tests/AutoShop.IntegrationTests      proyecto aparte: los unitarios siguen sin necesitar Docker
//     BaseDeDatosMySql                   Testcontainers: MySQL 8.4 en un contenedor, con database/schema.sql
//     ColeccionMySql / TestConMySql      un contenedor por ejecución, tablas vacías antes de cada test
//     RepositorioVehiculosMySqlTests     SQL, tipos, claves ajenas, transacción, fechas UTC, cancelación
//     ServicioInspeccionMySqlTests       el servicio del dominio de extremo a extremo, también en paralelo
//   RepositorioVehiculosMySql.LeerDecimal  el fallo que encontraron (paso 2)
//
// Para ejecutarlos (solo hace falta Docker arrancado; nada de 'docker compose up' antes):
//   dotnet test tests/AutoShop.IntegrationTests
//   dotnet test --filter Categoria!=Integracion      (todo menos estos, p. ej. sin Docker)
//
// Matices respecto al artículo:
//   - Testcontainers en lugar de levantar la base de datos a mano: el test arranca y destruye lo que necesita.
//   - Integración no sustituye a unitario: es más lento y cuando falla dice menos de DÓNDE está el fallo. Se usan
//     para lo que solo se ve con la pieza real (lección 21 vuelve sobre cuándo compensan).
// ============================================================================
public static class Avanzado10TestsIntegracion
{
    public static Task EjecutarAsync()
    {
        Paso1QueVeCadaTipoDeTest();
        Paso2ElFalloQueEncontraron();
        Paso3Aislamiento();
        return Task.CompletedTask;
    }

    private static void Paso1QueVeCadaTipoDeTest()
    {
        Console.WriteLine("\n--- Paso 1: qué ve cada tipo de test ---");
        (string Que, string Unitario, string Integracion)[] filas =
        [
            ("Conversión fila ↔ objeto", "sí (MapeadorVehiculosTests)", "sí"),
            ("El SQL es válido", "no", "sí"),
            ("Tipos de columna (DECIMAL, DATETIME)", "no", "sí"),
            ("Claves ajenas y transacciones", "no", "sí"),
            ("Concurrencia con el pool de conexiones", "no", "sí"),
            ("Tiempo por test", "~1 ms", "~10 ms + arrancar MySQL (s)"),
        ];
        foreach ((string que, string unitario, string integracion) in filas)
        {
            Console.WriteLine($"  {que,-40} unitario: {unitario,-28} integración: {integracion}");
        }
    }

    // Paso 2: los tests de integración fallaron al primer intento por algo que ningún unitario podía ver.
    private static void Paso2ElFalloQueEncontraron()
    {
        Console.WriteLine("\n--- Paso 2: el fallo que encontraron ---");
        decimal enCodigo = 250m;
        decimal desdeMySql = 250.0m;   // lo que devuelve GetDecimal para una columna DECIMAL(6, 1)
        decimal arreglado = desdeMySql / 1.000000000000000000000000000000000m;

        Console.WriteLine($"¿Iguales? {enCodigo == desdeMySql} · pero se imprimen \"{enCodigo.ToString(CultureInfo.InvariantCulture)} km/h\" y \"{desdeMySql.ToString(CultureInfo.InvariantCulture)} km/h\"");
        Console.WriteLine($"Un decimal guarda su escala (cifras decimales). Quitando los ceros sobrantes al leer: \"{arreglado.ToString(CultureInfo.InvariantCulture)} km/h\"");
        Console.WriteLine("El repositorio en memoria nunca tendría este fallo: devuelve el mismo objeto que se guardó.");
    }

    private static void Paso3Aislamiento()
    {
        Console.WriteLine("\n--- Paso 3: aislar los tests entre sí ---");
        Console.WriteLine("1. Un contenedor por EJECUCIÓN (ICollectionFixture): arrancar MySQL cuesta segundos; un test, milisegundos.");
        Console.WriteLine("2. Tablas vacías antes de CADA test: el resultado no depende del orden ni de lo que dejó otro test.");
        Console.WriteLine("3. Una sola colección: xUnit ejecuta sus tests uno detrás de otro, así no se pisan las tablas.");
        Console.WriteLine("4. Comprobar con SQL directo (ContarAsync), no con el repositorio que se está probando.");
    }
}

// ============================================================================
// Laboratorio de errores (avanzado 10)
// ============================================================================

// --- 1 · xUnit1041 (analizador de xUnit, error por TreatWarningsAsErrors): quitar [Collection(ColeccionMySql.Nombre)] ---
// [Trait("Categoria", "Integracion")]
// public sealed class ServicioInspeccionMySqlTests(BaseDeDatosMySql baseDeDatos) : TestConMySql(baseDeDatos) { ... }
// El parámetro del constructor no tiene de dónde salir. (Con IClassFixture<BaseDeDatosMySql> compilaría, pero
// arrancaría OTRO contenedor para esa clase, y en paralelo con el resto.)

// --- 2 · En ejecución: Docker parado → DockerUnavailableException (DotNet.Testcontainers.Builders) ---
// Testcontainers no encuentra el demonio de Docker. Arrancar Docker Desktop o filtrar: --filter Categoria!=Integracion

// --- 3 · En ejecución: quitar LimpiarAsync del InitializeAsync ---
// Los tests pasan uno a uno y fallan juntos (ContarAsync ve filas de otros tests): dependen del orden.
