namespace AutoShop.Store;

// Lección 23 · Un TIPO POR VALOR del dominio.
//
// Un neumático aquí es solo un par de datos (presión y desgaste): pequeño (16 + 4 bytes),
// inmutable y sin identidad propia (dos neumáticos con los mismos datos son "iguales").
// Cumple las pautas del artículo para ser struct.
//
// readonly record struct:
//   - struct   → se copia al asignar; vive DENTRO de lo que lo contiene (aquí, el array de Coche).
//   - readonly → todos los campos son de solo lectura: no puede haber "copias modificadas por error".
//   - record   → Equals/GetHashCode/== por valor generados (sin la reflexión lenta de ValueType.Equals),
//                ToString legible y 'with' para crear una copia cambiando algo.
public readonly record struct Neumatico(decimal PresionBar, int DesgastePorcentaje)
{
    public const decimal PresionRecomendada = 2.3m;

    public bool NecesitaCambio => DesgastePorcentaje >= 80;

    public bool PresionBaja => PresionBar < PresionRecomendada - 0.3m;

    // "Modificar" un tipo inmutable = devolver uno NUEVO. 'with' copia y cambia lo indicado.
    public Neumatico Inflado() => this with { PresionBar = PresionRecomendada };

    public static Neumatico Nuevo => new(PresionRecomendada, 0);
}
