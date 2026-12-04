namespace AutoShop.Store.Extensions;

// Método de extensión (extension method): un método ESTÁTICO, en una clase ESTÁTICA,
// cuyo primer parámetro lleva 'this'. Ese 'this' le dice al compilador qué tipo extiende.
//
//   "ducati".PrimeraMayuscula()   ← lo que escribes
//   StringExtensions.PrimeraMayuscula("ducati")   ← lo que compila de verdad (misma llamada en IL)
//
// Convención: la clase se llama <Tipo>Extensions.
public static class StringExtensions
{
    public static string PrimeraMayuscula(this string texto)
    {
        // Mejora frente al artículo: "" o null no revientan con IndexOutOfRange/NullReference.
        if (string.IsNullOrEmpty(texto))
        {
            return texto;
        }

        return char.ToUpper(texto[0]) + texto[1..];
    }
}
