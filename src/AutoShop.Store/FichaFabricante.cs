using System.Diagnostics.CodeAnalysis;
using System.Dynamic;
using System.Globalization;

namespace AutoShop.Store;

// Lección 14 · Un uso LEGÍTIMO de dynamic: datos cuya forma no se conoce al compilar.
//
// Cada fabricante envía la ficha técnica como texto "clave=valor" y cada uno manda campos distintos:
//   Ducati:  "par=124;peso=195;asiento=830"
//   Volvo:   "ejes=3;tara=9200;euro=6"
// No podemos escribir una clase con todas las propiedades posibles. DynamicObject permite que
//   ficha.Peso   se resuelva AL EJECUTAR, buscando "peso" en el diccionario.
//
// Cómo funciona: cuando el código hace ficha.Peso sobre una variable dynamic, el runtime (el
// "binder" de C#, en Microsoft.CSharp) pregunta al objeto si sabe resolver "Peso". Si hereda de
// DynamicObject, llama a TryGetMember; si devuelve false, se lanza RuntimeBinderException.
public sealed class FichaFabricante : DynamicObject
{
    private readonly Dictionary<string, decimal> _datos = new(StringComparer.OrdinalIgnoreCase);

    // Avanzado 18 · DynamicObject no es compatible con Native AOT (su constructor lleva [RequiresDynamicCode]): se
    // declara aquí para que el aviso llegue a quien la cree. Para AOT existe el indexador tipado ficha["peso"]...
    // pero el objeto sigue siendo un DynamicObject; una versión AOT sería una clase aparte sin esa base.
    [RequiresDynamicCode("FichaFabricante hereda de DynamicObject, que necesita generar código al ejecutar.")]
    public FichaFabricante(string texto)
    {
        foreach (string par in texto.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] partes = par.Split('=', 2);
            _datos[partes[0]] = decimal.Parse(partes[1], CultureInfo.InvariantCulture);
        }
    }

    // Acceso con tipos (sin dynamic): siempre disponible y comprobado por el compilador.
    public bool Tiene(string campo) => _datos.ContainsKey(campo);

    // Lección 16 · Indexador por string: la alternativa TIPADA a ficha.Peso con dynamic.
    //   ficha["peso"]  → decimal (el compilador sabe el tipo; un error de nombre se ve al ejecutar,
    //                    pero con un mensaje claro y sin RuntimeBinderException).
    // Mejoras frente al CsvRow del artículo:
    //   - Devuelve decimal, no dynamic (lección 14: dynamic "contagia" y no se comprueba).
    //   - Busca en un diccionario con comparador que ignora mayúsculas (no .ToUpper() en cada fila).
    //   - Si no existe, lanza KeyNotFoundException con el nombre del campo, no un "Sequence contains
    //     no matching element" de First(). Y existe TryGet para cuando faltar es normal (lección 12).
    public decimal this[string campo] =>
        _datos.TryGetValue(campo, out decimal valor)
            ? valor
            : throw new KeyNotFoundException($"La ficha no tiene el campo '{campo}'. Campos: {string.Join(", ", _datos.Keys)}.");

    public bool TryGet(string campo, out decimal valor) => _datos.TryGetValue(campo, out valor);

    public IEnumerable<string> Campos => _datos.Keys;

    // ficha.Peso  →  TryGetMember(binder.Name = "Peso")
    public override bool TryGetMember(GetMemberBinder binder, out object? result)
    {
        bool existe = _datos.TryGetValue(binder.Name, out decimal valor);
        result = existe ? valor : null;
        return existe;   // false → RuntimeBinderException en quien hizo ficha.Xxx
    }

    // Para que el depurador y las herramientas sepan qué "propiedades" tiene.
    public override IEnumerable<string> GetDynamicMemberNames() => _datos.Keys;
}
