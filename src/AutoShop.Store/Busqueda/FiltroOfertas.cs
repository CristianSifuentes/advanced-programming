using System.Linq.Expressions;

namespace AutoShop.Store.Busqueda;

// ============================================================================
// Avanzado 03 · Expresiones lambda. https://www.netmentor.es/entrada/lambda-expressions-csharp
//
// Un buscador del catálogo que se construye a base de lambdas:
//   FiltroOfertas filtro = new FiltroOfertas().DeMarca("BMW").PrecioMaximo(60_000m).Donde(o => o.Vehiculo.PotenciaMotor > 300);
//
// Cada condición es una lambda que CAPTURA un parámetro (marca, precio): un CLOSURE. El compilador mueve esa
// variable a un objeto oculto (una "display class") y la lambda la lee de ahí cuando se ejecuta, no al crearse.
//
// Las condiciones se guardan como Expression<Func<Oferta, bool>> y no como Func<Oferta, bool>:
//   Func<...>        → código compilado. Solo se puede EJECUTAR.
//   Expression<...>  → un ÁRBOL de objetos que describe la lambda (parámetro, propiedad, ==, constante...).
//                      Se puede leer, combinar, traducir a otro lenguaje (SQL en EF Core) y compilar a Func.
// La MISMA lambda escrita en el código se convierte en una cosa o en la otra según el tipo de destino.
// ============================================================================
public sealed class FiltroOfertas
{
    private readonly List<Expression<Func<Oferta, bool>>> _condiciones = [];
    private Func<Oferta, bool>? _compilado;   // compilar cuesta (genera IL): se hace una vez y se reutiliza

    public int Condiciones => _condiciones.Count;

    public FiltroOfertas DeMarca(string marca)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(marca);
        // 'marca' es un parámetro capturado: el árbol guarda una referencia al objeto que lo contiene.
        return Donde(o => o.Vehiculo.Marca.Equals(marca, StringComparison.OrdinalIgnoreCase));
    }

    public FiltroOfertas PrecioMaximo(decimal maximo)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximo);
        return Donde(o => o.Precio <= maximo);
    }

    public FiltroOfertas DelTipo<TVehiculo>()
        where TVehiculo : VehiculoMotorizado =>
        Donde(static o => o.Vehiculo is TVehiculo);   // static: no captura nada (CS8820 si lo intentara)

    // Cualquier condición extra: quien llama escribe la lambda y el compilador la convierte en árbol.
    public FiltroOfertas Donde(Expression<Func<Oferta, bool>> condicion)
    {
        ArgumentNullException.ThrowIfNull(condicion);
        _condiciones.Add(condicion);
        _compilado = null;
        return this;
    }

    // Une todas las condiciones con && en UN solo árbol: o => c1(o) && c2(o) && ...
    // Cada lambda tiene su propio parámetro 'o'; para unirlas se sustituye por uno común.
    public Expression<Func<Oferta, bool>> ComoExpresion()
    {
        ParameterExpression oferta = Expression.Parameter(typeof(Oferta), "o");
        Expression cuerpo = _condiciones.Count == 0
            ? Expression.Constant(true)   // sin condiciones, todo pasa
            : _condiciones
                .Select(c => new SustituirParametro(c.Parameters[0], oferta).Visit(c.Body))
                .Aggregate(Expression.AndAlso);

        return Expression.Lambda<Func<Oferta, bool>>(cuerpo, oferta);
    }

    public IEnumerable<Oferta> Aplicar(IEnumerable<Oferta> ofertas)
    {
        ArgumentNullException.ThrowIfNull(ofertas);
        _compilado ??= ComoExpresion().Compile();
        return ofertas.Where(_compilado);
    }

    public override string ToString() => ComoExpresion().ToString();

    // ExpressionVisitor recorre el árbol y permite devolver uno nuevo con nodos cambiados (los árboles son inmutables).
    private sealed class SustituirParametro(ParameterExpression antiguo, ParameterExpression nuevo) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) =>
            node == antiguo ? nuevo : base.VisitParameter(node);
    }
}
