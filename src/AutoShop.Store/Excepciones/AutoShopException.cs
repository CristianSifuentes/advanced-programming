namespace AutoShop.Store;

// Base de TODAS las excepciones del dominio AutoShop.
// Sirve para poder escribir catch (AutoShopException) y atrapar "cualquier regla del negocio
// que se ha incumplido" sin atrapar también los errores de programación (NullReference, etc.).
//
// abstract: nadie lanza "un error de AutoShop" genérico; se lanza uno concreto (CargaExcedida...).
//
// Los tres constructores son los que .NET recomienda para toda excepción (regla CA1032):
//   ()                    → sin mensaje (se usa el del tipo)
//   (mensaje)             → el caso normal
//   (mensaje, inner)      → para ENVOLVER otra excepción sin perder la original (InnerException)
// Ya no hace falta [Serializable] ni el constructor (SerializationInfo, StreamingContext):
// la serialización binaria de excepciones está obsoleta desde .NET 8 (SYSLIB0051).
public abstract class AutoShopException : Exception
{
    protected AutoShopException()
    {
    }

    protected AutoShopException(string message) : base(message)
    {
    }

    protected AutoShopException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
