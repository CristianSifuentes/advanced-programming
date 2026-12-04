namespace AutoShop.Store;

// Clase estática de reportes: compara recibir un tipo anónimo con 'dynamic' (lo que propone
// el artículo) frente a recibir un tipo con nombre (record).
public static class Reportes
{
    // ⚠️ Antiejemplo: NO lo copies en código real.
    // 'dynamic' desactiva las comprobaciones del compilador: d.Marca se resuelve AL EJECUTAR.
    // Si el objeto es un tipo anónimo creado en OTRO ensamblado (AutoShop.App), falla siempre,
    // aunque la propiedad exista: el tipo anónimo es internal y desde aquí no se ve.
    public static string MarcaDesdeDinamico(dynamic dato) => (string)dato.Marca;

    // ✅ Correcto: el parámetro tiene tipo; un nombre mal escrito es un error de compilación.
    public static string Linea(ResumenVehiculo resumen) =>
        $"{resumen.Tipo}: {resumen.Marca} ({resumen.Mph} mph)";
}
