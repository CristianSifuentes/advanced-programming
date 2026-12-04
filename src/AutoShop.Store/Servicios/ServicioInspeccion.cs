using System.Globalization;
using System.Runtime.CompilerServices;
using AutoShop.Store.Eventos;
using AutoShop.Store.Inspeccion;
using AutoShop.Store.Registro;
using AutoShop.Store.Textos;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AutoShop.Store;

// Resultado de una inspección (record: datos inmutables con igualdad por valor, lección 10).
public sealed record InformeInspeccion(
    string Matricula,
    bool Aprobado,
    DateTimeOffset Fecha,
    DateTimeOffset? FechaLimiteReparacion,
    IReadOnlyList<string> Defectos)
{
    // Avanzado 08 · Un record NO es inmutable "en profundidad": sus propiedades no se reasignan, pero si una es una
    // lista, la LISTA sí puede cambiar. Antes, quien llamaba a InspeccionarAsync(m, defectos, ...) con una List y la
    // modificaba después, cambiaba también el informe ya emitido. Ahora se guarda una COPIA inmutable.
    public IReadOnlyList<string> Defectos { get; init; } = [.. Defectos ?? throw new ArgumentNullException(nameof(Defectos))];

    // Avanzado 16 · La igualdad que GENERA un record compara cada propiedad con EqualityComparer<T>.Default. Para una
    // lista eso es comparar REFERENCIAS: dos informes idénticos, cada uno con su copia de ["Frenos"], NO eran
    // iguales, y un HashSet<InformeInspeccion> los guardaba dos veces. Se sustituye por una igualdad que compara
    // los defectos elemento a elemento (en orden: el orden es el de las reglas, y forma parte del informe).
    // Si se escribe Equals, hay que escribir GetHashCode con los MISMOS datos: iguales ⇒ mismo hash.
    public bool Equals(InformeInspeccion? other) =>
        other is not null
        && Matricula == other.Matricula
        && Aprobado == other.Aprobado
        && Fecha == other.Fecha
        && FechaLimiteReparacion == other.FechaLimiteReparacion
        && Defectos.SequenceEqual(other.Defectos, StringComparer.Ordinal);

    public override int GetHashCode()
    {
        HashCode hash = new();
        hash.Add(Matricula, StringComparer.Ordinal);
        hash.Add(Aprobado);
        hash.Add(Fecha);
        hash.Add(FechaLimiteReparacion);
        foreach (string defecto in Defectos)
        {
            hash.Add(defecto, StringComparer.Ordinal);
        }

        return hash.ToHashCode();
    }
}

public sealed class VehiculoNoEncontradoException : AutoShopException
{
    public string Matricula { get; } = string.Empty;

    public VehiculoNoEncontradoException()
    {
    }

    public VehiculoNoEncontradoException(string matricula) : base($"No hay ningún vehículo con matrícula {matricula}.")
    {
        Matricula = matricula;
    }

    public VehiculoNoEncontradoException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

// Lección 18 · La clase que se prueba CON MOCKS (el ArticulosServicio del artículo).
//
// Tiene LÓGICA propia (qué es aprobar, cuándo avisar, qué plazo dar) y tres DEPENDENCIAS que
// recibe en el constructor (inyección de dependencias "a mano"):
//   IRepositorioVehiculos → datos
//   INotificador          → efectos hacia fuera (emails)
//   TimeProvider          → la hora
// Un test unitario prueba la lógica y SIMULA las tres: sin base de datos, sin emails y con una hora fija.
//
// Lección 35 · CONSTRUCTOR PRIMARIO: los parámetros van junto al nombre de la clase y el constructor
// clásico desaparece. Los parámetros se pueden usar en TODA la clase... pero NO son campos readonly:
// si un método usara 'repositorio' directamente, el compilador lo guardaría en un campo oculto MUTABLE
// (cualquier método podría hacer repositorio = null). Por eso aquí cada parámetro se usa UNA vez, para
// inicializar un campo 'private readonly' con la convención de siempre (_nombre). Así se mantienen:
//   - readonly (nadie lo reasigna),
//   - la validación de la lección 24 (en el inicializador, con ?? throw: no hay cuerpo de constructor),
//   - y la duda del artículo sobre nombres desaparece: dentro de los métodos solo se ve _repositorio.
//
// Avanzado 17 · Cuarta dependencia, OPCIONAL: ILogger<ServicioInspeccion>. Sin ella se usa NullLogger (no registra
// nada), así que todo el código y los tests anteriores siguen igual. Con un contenedor de dependencias (la API) se
// inyecta sola.
public sealed class ServicioInspeccion(
    IRepositorioVehiculos repositorio,
    INotificador notificador,
    TimeProvider reloj,
    ILogger<ServicioInspeccion>? registro = null)
{
    public static readonly TimeSpan PlazoReparacion = TimeSpan.FromDays(30);

    // Lección 24: los tipos sin '?' son una PROMESA que comprueba el compilador, no el CLR.
    // Aun así puede llegar null: código sin Nullable activado, 'null!', reflexión o un contenedor
    // de dependencias mal configurado. Mejor fallar AQUÍ, con el nombre del parámetro, que con un
    // NullReferenceException en mitad de una inspección. (Antes: ArgumentNullException.ThrowIfNull
    // en el cuerpo del constructor; ThrowIfNull no devuelve nada, así que en un inicializador va ?? throw.)
    private readonly IRepositorioVehiculos _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
    private readonly INotificador _notificador = notificador ?? throw new ArgumentNullException(nameof(notificador));
    private readonly TimeProvider _reloj = reloj ?? throw new ArgumentNullException(nameof(reloj));
    private readonly ILogger _registro = registro ?? NullLogger<ServicioInspeccion>.Instance;

    // Avanzado 02 · Evento: cada inspección terminada se publica. Estadísticas, auditoría o una pantalla
    // se enteran suscribiéndose; el servicio no tiene que conocerlos (bajo acoplamiento).
    public event EventHandler<InspeccionCompletadaEventArgs>? InspeccionCompletada;

    // Avanzado 07 · Asíncrono de punta a punta ("async all the way"): el servicio espera al repositorio y al
    // notificador con await. Mezclar (.Result, .Wait(), GetAwaiter().GetResult()) bloquea un hilo y puede
    // provocar bloqueos mutuos o agotar el thread pool (lección 19).
    public async Task<InformeInspeccion> InspeccionarAsync(
        string matriculaEntrada,
        IReadOnlyList<string> defectos,
        string emailDueno,
        CancellationToken cancelacion = default)
    {
        ArgumentNullException.ThrowIfNull(defectos);
        ArgumentException.ThrowIfNullOrWhiteSpace(emailDueno);

        // Lección 20: la matrícula se valida y normaliza con una expresión regular ("1234-bcd" → "1234 BCD").
        // Lección 22: ahora a través del tipo Matricula (TryParse usa esa misma regex).
        Matricula matricula = ParsearMatricula(matriculaEntrada);
        // A partir de aquí, 'matricula' se pasa a métodos que piden string (Buscar, GuardarInspeccion...)
        // sin escribir nada: la conversión implícita Matricula → string lo hace sola.

        // Lección 24: '??' + 'throw' (expresión throw, C# 7): o hay vehículo, o se lanza. Después de esta
        // línea el compilador SABE que 'vehiculo' no es null (es VehiculoMotorizado, sin '?').
        // Avanzado 17 · Un ÁMBITO (scope): todos los logs escritos dentro llevan la propiedad Matricula, también los
        // del repositorio o del notificador, sin pasársela. Se cierra con el using.
        using IDisposable? ambito = RegistroTaller.AmbitoInspeccion(_registro, matricula);

        VehiculoMotorizado? vehiculo = await _repositorio.BuscarAsync(matricula, cancelacion);
        if (vehiculo is null)
        {
            RegistroTaller.VehiculoNoEncontrado(_registro, matricula);
            throw new VehiculoNoEncontradoException(matricula);
        }

        return await RegistrarAsync(matricula, vehiculo, defectos, emailDueno, cancelacion);
    }

    // Avanzado 01 · Los defectos ya no llegan escritos: los DESCUBRE el inspector, que es una lista de
    // delegados (ReglaInspeccion). El servicio no sabe qué reglas hay; solo las ejecuta.
    public async Task<InformeInspeccion> InspeccionarAsync(
        string matriculaEntrada,
        Inspector inspector,
        string emailDueno,
        CancellationToken cancelacion = default)
    {
        ArgumentNullException.ThrowIfNull(inspector);
        ArgumentException.ThrowIfNullOrWhiteSpace(emailDueno);

        Matricula matricula = ParsearMatricula(matriculaEntrada);
        VehiculoMotorizado vehiculo = await _repositorio.BuscarAsync(matricula, cancelacion)
            ?? throw new VehiculoNoEncontradoException(matricula);

        return await RegistrarAsync(matricula, vehiculo, inspector.Revisar(vehiculo), emailDueno, cancelacion);
    }

    // Avanzado 07 · Varias inspecciones A LA VEZ. Las esperas (red, base de datos) se solapan: el tiempo total se
    // parece al de la más lenta, no a la suma. Task.WhenAll espera a todas y, si alguna falla, relanza la primera
    // excepción (las demás quedan en la propiedad Exception del Task).
    // SemaphoreSlim limita cuántas van a la vez: sin límite, 1.000 matrículas serían 1.000 conexiones simultáneas.
    public async Task<IReadOnlyList<InformeInspeccion>> InspeccionarVariasAsync(
        IEnumerable<string> matriculas,
        Inspector inspector,
        string emailDueno,
        int maximoEnParalelo = 4,
        CancellationToken cancelacion = default)
    {
        ArgumentNullException.ThrowIfNull(matriculas);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximoEnParalelo);

        using SemaphoreSlim limite = new(maximoEnParalelo);
        IEnumerable<Task<InformeInspeccion>> tareas = matriculas.Select(async matricula =>
        {
            await limite.WaitAsync(cancelacion);
            try
            {
                return await InspeccionarAsync(matricula, inspector, emailDueno, cancelacion);
            }
            finally
            {
                limite.Release();
            }
        });

        return await Task.WhenAll(tareas);   // el resultado respeta el ORDEN de entrada, no el de terminación
    }

    // Avanzado 09 · La misma inspección con el PATRÓN RESULT: los fallos esperables (matrícula mal escrita, vehículo
    // que no está, motor encendido) no lanzan excepciones, viajan por el raíl de error. Cada paso es una línea.
    // Las excepciones siguen existiendo para lo que no es negocio: argumentos null, la base de datos caída...
    public async Task<Resultado<InformeInspeccion>> IntentarInspeccionarAsync(
        string matriculaEntrada,
        Inspector inspector,
        string emailDueno,
        CancellationToken cancelacion = default)
    {
        ArgumentNullException.ThrowIfNull(inspector);
        ArgumentException.ThrowIfNullOrWhiteSpace(emailDueno);

        Resultado<InformeInspeccion> resultado = await InspeccionEnRailesAsync(matriculaEntrada, inspector, emailDueno, cancelacion);
        if (!resultado.Exito)
        {
            RegistroTaller.InspeccionRechazada(_registro, resultado.Errores[0]);   // Avanzado 17: el raíl de error también se registra
        }

        return resultado;
    }

    private Task<Resultado<InformeInspeccion>> InspeccionEnRailesAsync(
        string matriculaEntrada,
        Inspector inspector,
        string emailDueno,
        CancellationToken cancelacion)
    {
        return Resultado<string>.Ok(matriculaEntrada ?? string.Empty)
            .Bind(LeerMatricula)
            .BindAsync(matricula => BuscarParaInspeccionAsync(matricula, cancelacion))
            .EnsureAsync(
                encontrado => !encontrado.Vehiculo.MotorEncendido,
                encontrado => $"{encontrado.Vehiculo.Marca} {encontrado.Vehiculo.Modelo}: hay que apagar el motor antes de inspeccionar.")
            .MapAsync(encontrado => RegistrarAsync(
                encontrado.Matricula, encontrado.Vehiculo, inspector.Revisar(encontrado.Vehiculo), emailDueno, cancelacion));
    }

    // Avanzado 12 · Inspeccionar una FLOTA que llega como secuencia asíncrona (las matrículas de MySQL, por ejemplo)
    // y devolver cada resultado en cuanto está, también como secuencia asíncrona. Ni la entrada ni la salida se
    // cargan enteras en memoria, y quien consume puede parar cuando quiera (break): entonces ya no se inspeccionan
    // las demás. Con Resultado, un vehículo que falla no corta la secuencia.
    // La validación de argumentos va fuera del iterador (función local): salta al llamar, no al recorrer.
    public IAsyncEnumerable<Resultado<InformeInspeccion>> InspeccionarFlotaAsync(
        IAsyncEnumerable<string> matriculas,
        Inspector inspector,
        string emailDueno)
    {
        ArgumentNullException.ThrowIfNull(matriculas);
        ArgumentNullException.ThrowIfNull(inspector);
        ArgumentException.ThrowIfNullOrWhiteSpace(emailDueno);
        return Recorrer();

        async IAsyncEnumerable<Resultado<InformeInspeccion>> Recorrer([EnumeratorCancellation] CancellationToken cancelacion = default)
        {
            await foreach (string matricula in matriculas.WithCancellation(cancelacion))
            {
                yield return await IntentarInspeccionarAsync(matricula, inspector, emailDueno, cancelacion);
            }
        }
    }

    private static Resultado<Matricula> LeerMatricula(string texto) =>
        Matricula.TryParse(texto, null, out Matricula matricula)
            ? matricula   // conversión implícita a Resultado<Matricula> (curso intermedio, lección 22)
            : Resultado<Matricula>.Error($"'{texto}' no es una matrícula válida (formato 1234 BCD).");

    private async Task<Resultado<(Matricula Matricula, VehiculoMotorizado Vehiculo)>> BuscarParaInspeccionAsync(
        Matricula matricula,
        CancellationToken cancelacion) =>
        (await _repositorio.BuscarAsync(matricula, cancelacion))
            .AResultado($"No hay ningún vehículo con matrícula {matricula}.")
            .Map(vehiculo => (matricula, vehiculo));

    private static Matricula ParsearMatricula(string matriculaEntrada) =>
        Matricula.TryParse(matriculaEntrada, null, out Matricula matricula)
            ? matricula
            : throw new ArgumentException($"'{matriculaEntrada}' no es una matrícula válida (formato 1234 BCD).", nameof(matriculaEntrada));

    private async Task<InformeInspeccion> RegistrarAsync(
        Matricula matricula,
        VehiculoMotorizado vehiculo,
        IReadOnlyList<string> defectos,
        string emailDueno,
        CancellationToken cancelacion)
    {
        vehiculo.Inspeccionar();

        // Lección 32 · Asignación condicional nula (C# 14): 'a?.B = valor' asigna SOLO si 'a' no es null.
        // Un vehículo puede no tener propietario registrado (Propietario es Cliente?). Si lo tiene y aún no
        // conocíamos su email, se guarda el que nos han dado. Antes de C# 14:
        //   if (vehiculo.Propietario is not null) { vehiculo.Propietario.Email ??= emailDueno; }
        vehiculo.Propietario?.Email ??= emailDueno;

        DateTimeOffset ahora = _reloj.GetUtcNow();
        bool aprobado = defectos.Count == 0;
        DateTimeOffset? limite = aprobado ? null : ahora + PlazoReparacion;

        await _repositorio.GuardarInspeccionAsync(matricula, aprobado, ahora, cancelacion);
        RegistroTaller.InspeccionRegistrada(_registro, matricula, aprobado, defectos.Count);

        // Solo se avisa si hay algo que reparar.
        if (!aprobado)
        {
            // Avanzado 14 · Antes: $"...Plazo para repararlo: {limite:dd/MM/yyyy}." En una interpolación, el formato usa
            // la cultura del HILO, y en dd/MM/yyyy la '/' es "el separador de fecha de la cultura": en una máquina
            // alemana salía "03.01.2027". Ahora el texto y el formato salen del idioma del propietario.
            CultureInfo idioma = vehiculo.Propietario?.Idioma ?? TextosTaller.IdiomaPorDefecto;
            await _notificador.EnviarAsync(
                emailDueno,
                TextosTaller.Formatear(nameof(Mensajes.InspeccionDesfavorable), idioma,
                    vehiculo.Marca, vehiculo.Modelo, matricula.ToString(), string.Join(", ", defectos), limite),
                cancelacion);

            // También con asignación compuesta (+=, -=, ??=...). Con ++ no: CS1059 (laboratorio 32).
            vehiculo.Propietario?.AvisosRecibidos += 1;
            RegistroTaller.AvisoEnviado(_registro, RegistroTaller.Enmascarar(emailDueno));
        }

        InformeInspeccion informe = new(matricula, aprobado, ahora, limite, defectos);
        InspeccionCompletada?.Invoke(this, new InspeccionCompletadaEventArgs(informe));
        return informe;
    }
}
