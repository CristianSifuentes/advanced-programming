using AutoShop.Store;

namespace AutoShop.Tests.Dobles;

// Lección 30 · Dobles de prueba ESCRITOS A MANO. Son clases normales que implementan la interfaz
// (o heredan de la clase abstracta). Nombres según Gerard Meszaros (xUnit Test Patterns), los que
// usa el artículo y casi toda la literatura:
//
//   Dummy  se pasa porque hace falta, pero NO debe usarse        → NotificadorDummy
//   Stub   devuelve respuestas fijas, sin lógica                 → RepositorioStub
//   Spy    un stub que además APUNTA lo que le hicieron           → NotificadorEspia
//   Mock   se programa con EXPECTATIVAS y se verifica (Moq)      → ServicioInspeccionTests
//   Fake   implementación de verdad, pero simplificada            → RelojFalso, RepositorioVehiculosEnMemoria

// Dummy: si alguien lo usa, el test falla. Así el test demuestra que NO se notifica.
internal sealed class NotificadorDummy : INotificador
{
    public void Enviar(string destinatario, string mensaje) =>
        throw new InvalidOperationException("Un dummy no debería usarse: ¿se ha notificado sin motivo?");
}

// Stub: da igual qué matrícula pidan, siempre el mismo vehículo. Guardar no hace nada.
// Lección 35: constructor primario. Aquí SÍ se usa el parámetro dentro de un método (Buscar), así que el
// compilador lo captura en un campo oculto. Para un doble de prueba de dos líneas es razonable.
internal sealed class RepositorioStub(VehiculoMotorizado? vehiculo) : IRepositorioVehiculos
{
    public VehiculoMotorizado? Buscar(string matricula) => vehiculo;

    public void GuardarInspeccion(string matricula, bool aprobado, DateTimeOffset fecha)
    {
    }
}

// Spy: no decide nada; registra. El test consulta después lo que quedó registrado (con Assert normales).
internal sealed class NotificadorEspia : INotificador
{
    public List<(string Destinatario, string Mensaje)> Enviados { get; } = [];

    public void Enviar(string destinatario, string mensaje) => Enviados.Add((destinatario, mensaje));
}

// Fake: un reloj que funciona de verdad (da la hora, avanza)... pero lo maneja el test.
// TimeProvider es una clase abstracta con métodos virtual: basta sobrescribir GetUtcNow y la zona.
// (Microsoft publica uno igual en el paquete Microsoft.Extensions.TimeProvider.Testing: FakeTimeProvider.)
internal sealed class RelojFalso : TimeProvider
{
    private DateTimeOffset _ahora;

    public RelojFalso(DateTimeOffset inicio) => _ahora = inicio;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;   // igual en cualquier máquina

    public override DateTimeOffset GetUtcNow() => _ahora;

    public void Avanzar(TimeSpan cuanto) => _ahora += cuanto;
}
