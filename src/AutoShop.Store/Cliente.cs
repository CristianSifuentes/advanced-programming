using System.Globalization;
using AutoShop.Store.Textos;

namespace AutoShop.Store;

// Lección 24 · Un tipo con == SOBRESCRITO, que es justo el caso en que el artículo
// avisa de que "x == null" puede no hacer lo que parece.
//
// Dos clientes son el mismo si tienen el mismo NIF (igualdad por valor en una CLASE).
// Al sobrescribir ==, cada "cliente == null" del programa LLAMA a este operador.
// Por eso aquí dentro hay que comprobar null con 'is null', que nunca llama a ningún operador:
//   if (izquierda == null) ...   ← dentro de operator == se llamaría a sí mismo: recursión infinita
//                                  (StackOverflowException, que ni siquiera se puede capturar).
public sealed class Cliente : IEquatable<Cliente>
{
    public Cliente(string nif, string nombre, string? email = null)
    {
        // Lección 24: validar ENTRADAS. ThrowIfNullOrWhiteSpace lanza ArgumentNullException si es null
        // y ArgumentException si está vacío o en blanco, con el nombre del parámetro ya puesto.
        ArgumentException.ThrowIfNullOrWhiteSpace(nif);
        ArgumentException.ThrowIfNullOrWhiteSpace(nombre);
        Nif = nif.Trim().ToUpperInvariant();
        Nombre = nombre;
        Email = email;
    }

    public string Nif { get; }

    public string Nombre { get; }

    // string? (con Nullable activado): el compilador OBLIGA a comprobarlo antes de usarlo.
    // Un cliente puede no haber dado email: null aquí significa "no lo sabemos", no un error.
    public string? Email { get; set; }

    // Avanzado 14 · Idioma del cliente: en él se le escriben los avisos (palabras, fechas y números).
    public CultureInfo Idioma { get; init; } = TextosTaller.IdiomaPorDefecto;

    // Lección 32: lo incrementa ServicioInspeccion con 'Propietario?.AvisosRecibidos += 1'.
    public int AvisosRecibidos { get; internal set; }

    public bool Equals(Cliente? other) =>
        other is not null && (ReferenceEquals(this, other) || Nif == other.Nif);

    public override bool Equals(object? obj) => Equals(obj as Cliente);

    public override int GetHashCode() => Nif.GetHashCode(StringComparison.Ordinal);

    // Bien escrito: los dos lados pueden ser null y ninguno se desreferencia sin comprobarlo.
    public static bool operator ==(Cliente? izquierda, Cliente? derecha) =>
        izquierda is null ? derecha is null : izquierda.Equals(derecha);

    public static bool operator !=(Cliente? izquierda, Cliente? derecha) => !(izquierda == derecha);

    public override string ToString() => $"{Nombre} ({Nif})";
}
