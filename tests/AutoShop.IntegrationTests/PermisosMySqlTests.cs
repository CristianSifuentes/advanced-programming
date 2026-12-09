using MySqlConnector;

namespace AutoShop.IntegrationTests;

// Avanzado 21 · Los permisos son parte de lo que se despliega, así que se prueban. Los demás tests de integración
// ya demuestran que al usuario de la aplicación NO LE FALTA nada (usan su cuenta); estos demuestran que NO LE SOBRA:
// lo que la aplicación nunca hace, la base de datos lo rechaza.
[Collection(ColeccionMySql.Nombre)]
[Trait("Categoria", "Integracion")]
public sealed class PermisosMySqlTests(BaseDeDatosMySql baseDeDatos) : TestConMySql(baseDeDatos)
{
    private async Task<int> EjecutarComoAplicacionAsync(string sql)
    {
        await using MySqlConnection conexion = new(BaseDeDatos.CadenaConexion);
        await conexion.OpenAsync();
        await using MySqlCommand comando = new(sql, conexion);
        return await comando.ExecuteNonQueryAsync();
    }

    [Theory]
    [InlineData("DELETE FROM inspecciones")]
    [InlineData("UPDATE inspecciones SET aprobado = 1")]                       // el historial no se reescribe
    [InlineData("DELETE FROM vehiculos")]
    [InlineData("DELETE FROM clientes")]
    [InlineData("DROP TABLE inspecciones")]
    [InlineData("ALTER TABLE vehiculos ADD COLUMN color VARCHAR(20)")]
    [InlineData("CREATE TABLE otra (id INT)")]
    [InlineData("SELECT * FROM mysql.user")]                                  // fuera de su base de datos
    public async Task LaAplicacion_NoPuedeHacerLoQueNoNecesita(string sql)
    {
        MySqlException error = await Assert.ThrowsAsync<MySqlException>(() => EjecutarComoAplicacionAsync(sql));

        Assert.Contains("denied", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    // La lista EXACTA: un GRANT añadido "por si acaso" rompe este test y obliga a explicarlo en una revisión.
    [Fact]
    public async Task LosPermisos_SonExactamenteLosDePermisosSql()
    {
        await using MySqlConnection conexion = new(BaseDeDatos.CadenaConexionAdmin);
        await conexion.OpenAsync();
        await using MySqlCommand comando = new($"SHOW GRANTS FOR '{BaseDeDatosMySql.UsuarioAplicacion}'@'%'", conexion);
        List<string> permisos = [];
        await using (MySqlDataReader lector = await comando.ExecuteReaderAsync())
        {
            while (await lector.ReadAsync())
            {
                permisos.Add(lector.GetString(0));
            }
        }

        Assert.Equal(
            [
                "GRANT SELECT, INSERT ON `autoshop`.`inspecciones` TO `autoshop_app`@`%`",
                "GRANT SELECT, INSERT, UPDATE ON `autoshop`.`clientes` TO `autoshop_app`@`%`",
                "GRANT SELECT, INSERT, UPDATE ON `autoshop`.`vehiculos` TO `autoshop_app`@`%`",
                "GRANT USAGE ON *.* TO `autoshop_app`@`%`",       // USAGE = conectarse, nada más
            ],
            permisos.Order(StringComparer.Ordinal));
    }
}
