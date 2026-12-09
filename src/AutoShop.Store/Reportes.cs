using System.Diagnostics.CodeAnalysis;

namespace AutoShop.Store;

// Clase estática de reportes: compara recibir un tipo anónimo con 'dynamic' (lo que propone
// el artículo) frente a recibir un tipo con nombre (record).
public static class Reportes
{
    // ⚠️ Antiejemplo: NO lo copies en código real.
    // 'dynamic' desactiva las comprobaciones del compilador: d.Marca se resuelve AL EJECUTAR.
    // Si el objeto es un tipo anónimo creado en OTRO ensamblado (AutoShop.App), falla siempre,
    // aunque la propiedad exista: el tipo anónimo es internal y desde aquí no se ve.
    //
    // Avanzado 18 · Native AOT: 'dynamic' necesita generar código AL EJECUTAR, y en AOT no hay compilador JIT.
    // AutoShop.Store se declara IsAotCompatible, y el analizador marcó esta línea (IL2026, IL3050). En vez de
    // silenciarlo, se DECLARA: [RequiresDynamicCode] pasa el aviso a quien llame, que decide si lo acepta.
    [RequiresDynamicCode("dynamic genera código al ejecutar: no funciona con Native AOT.")]
    [RequiresUnreferencedCode("dynamic busca miembros por nombre: el recorte (trimming) puede haberlos quitado.")]
    public static string MarcaDesdeDinamico(dynamic dato) => (string)dato.Marca;

    // ✅ Correcto: el parámetro tiene tipo; un nombre mal escrito es un error de compilación.
    public static string Linea(ResumenVehiculo resumen) =>
        $"{resumen.Tipo}: {resumen.Marca} ({resumen.Mph} mph)";
}
