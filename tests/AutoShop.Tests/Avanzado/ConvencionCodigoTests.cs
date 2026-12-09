using System.Xml.Linq;

namespace AutoShop.Tests.Avanzado;

// Avanzado 20 · La convención "tipo explícito a la izquierda, new() a la derecha" la comprueba el compilador. Estos
// tests protegen la CONFIGURACIÓN que lo hace posible: si alguien baja la severidad o quita EnforceCodeStyleInBuild,
// la convención dejaría de comprobarse en silencio (todo seguiría compilando).
public class ConvencionCodigoTests
{
    private static readonly string Raiz = BuscarRaiz();

    private static string BuscarRaiz()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "AutoShop.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("No se encontró la raíz del repositorio (AutoShop.slnx).");
    }

    // Solo la sección [*.cs]: las excepciones por archivo (la lección 20) van en secciones propias.
    private static Dictionary<string, string> ReglasCs()
    {
        Dictionary<string, string> reglas = new(StringComparer.Ordinal);
        bool enCs = false;
        foreach (string linea in File.ReadLines(Path.Combine(Raiz, ".editorconfig")).Select(l => l.Trim()))
        {
            if (linea.StartsWith('['))
            {
                enCs = linea == "[*.cs]";
            }
            else if (enCs && linea.Split('=', 2, StringSplitOptions.TrimEntries) is [var clave, var valor] && !clave.StartsWith('#'))
            {
                reglas[clave] = valor;
            }
        }

        return reglas;
    }

    [Theory]
    [InlineData("dotnet_diagnostic.IDE0008.severity", "warning")]
    [InlineData("dotnet_diagnostic.IDE0090.severity", "warning")]
    [InlineData("csharp_style_var_elsewhere", "false:warning")]
    [InlineData("csharp_style_implicit_object_creation_when_type_is_apparent", "true:warning")]
    public void EditorConfig_DefineLaConvencionComoAviso(string regla, string valor) =>
        Assert.Equal(valor, ReglasCs().GetValueOrDefault(regla));

    [Theory]
    [InlineData("EnforceCodeStyleInBuild")]
    [InlineData("TreatWarningsAsErrors")]
    public void DirectoryBuildProps_ConvierteLosAvisosDeEstiloEnErrores(string propiedad)
    {
        XDocument props = XDocument.Load(Path.Combine(Raiz, "Directory.Build.props"));

        Assert.Equal("true", props.Descendants(propiedad).Single().Value);
    }
}
