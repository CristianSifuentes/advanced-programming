namespace AutoShop.Store;


/// <summary>
/// Una implementación concreta en programación es el código real y funcional que escribe cómo se ejecuta una 
/// tarea específica, a diferencia de una interfaz o clase abstracta que solo define qué se debe hacer.
/// </summary>
public interface IInspeccionable
{
    // no se puede instanciar, solo se puede implementar en clases
    // no se indica como se implementa, solo se indica que debe implementarse
    void Inspeccionar();
} 