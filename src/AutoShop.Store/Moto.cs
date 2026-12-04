namespace AutoShop.Store;

public class Moto : VehiculoMotorizado, IEvaluable
{
    // Las propiedades permiten establecer información común entre diferentes clases.
    // Lección 34 · Antes era { get; set; } y solo el CONSTRUCTOR validaba: 'moto.Cilindrada = 0' compilaba
    // y dejaba una moto imposible. Con 'field' la validación va en el setter sin escribir un campo a mano,
    // y el constructor pasa por ella como cualquier otro.
    public int Cilindrada
    {
        get;
        set => field = Validar.MayorQueCero(value, nameof(Cilindrada));
    }
    public bool EstaAprobado { get; private set; }
    // Tipo nullable: empieza en null (sin evaluar) y solo Evaluar() le da un valor.
    public DateTime? FechaEvaluacion { get; private set; }
    public string Observaciones { get; private set; } = string.Empty;

    public DateTime? FechaInspeccion { get; private set; }

    // HasValue: true si hay fecha, false si es null. Es una PROPIEDAD, no un método
    // (el artículo escribe HasValue(), que da CS1955).
    public bool FueEvaluada => FechaEvaluacion.HasValue;

    // Operador "elevado" (lifted): DateTime - DateTime? da TimeSpan?.
    // Si FechaEvaluacion es null, la resta da null y ?.Days también: sin if y sin excepción.
    public int? DiasDesdeEvaluacion => (Reloj.GetLocalNow().DateTime - FechaEvaluacion)?.Days;

    // Lección 18 · El reloj como DEPENDENCIA.
    // Antes, Evaluar() usaba DateTime.Now directamente: un test no podía saber la hora exacta ni
    // simular "han pasado 40 días". TimeProvider (.NET 8+) es una clase ABSTRACTA con métodos
    // virtuales (GetUtcNow, GetLocalNow...): en producción se usa TimeProvider.System (el reloj real)
    // y en un test se pasa uno simulado (un mock o un fake).
    // init: se puede cambiar al crear la moto (new Moto(...) { Reloj = relojDePrueba }) y luego no.
    public TimeProvider Reloj { get; init; } = TimeProvider.System;

    // Leer un nullable de forma segura: comprobar HasValue ANTES de usar Value.
    // (Value sobre un null lanza InvalidOperationException).
    public string EstadoEvaluacion()
    {
        if (FechaEvaluacion.HasValue)
        {
            DateTime fecha = FechaEvaluacion.Value;   // aquí es seguro: sabemos que hay valor
            return $"{(EstaAprobado ? "Aprobada" : "Suspendida")} el {fecha:dd/MM/yyyy HH:mm}";
        }

        return "Pendiente de evaluación";
    }

    public Moto(
        string marca,
        string modelo,
        decimal velocidadMaxima,
        int numeroRuedas,
        decimal potenciaMotor,
        string tipoCombustible,
        int cilindrada)
        : base(marca, modelo, velocidadMaxima, numeroRuedas, potenciaMotor, tipoCombustible)
    {
        // Lección 15: el mismo Validar.MayorQueCero, ahora genérico, sirve para un int (T = int).
        Cilindrada = cilindrada;   // el setter valida (lección 34)
    }

    public override string Tipo => "Moto";

    // Potencia en kilovatios: los permisos de conducir se definen en kW, no en caballos.
    public decimal PotenciaKw => Math.Round(PotenciaMotor * 0.7457m, 1);

    // Lección 13 · Operador ternario ANIDADO (permiso de conducir en España/UE, simplificado).
    // Se lee de arriba abajo como una cadena de if / else if: gana la PRIMERA condición que se cumpla.
    // El ?: es asociativo por la DERECHA:  a ? b : c ? d : e   ≡   a ? b : (c ? d : e)
    // pero las condiciones se EVALÚAN de izquierda a derecha y solo hasta la primera true.
    // (El artículo dice que "se ejecutan de derecha a izquierda": eso es la agrupación, no la ejecución.)
    //
    // Formateado así, una condición por línea, un ternario anidado es legible. En una sola línea no.
    // Con más casos o condiciones más complejas, mejor un switch con patrones (ver la lección 13).
    public string PermisoNecesario =>
        Cilindrada <= 50 ? "AM" :
        Cilindrada <= 125 && PotenciaKw <= 11m ? "A1" :
        PotenciaKw <= 35m ? "A2" :
        "A";

    protected override string DetalleEspecifico() => $"{Cilindrada} cc";

    public override void Acelerar()
    {
        Console.WriteLine("Acelerando motocicleta...");
    }

    public override void Arrancar()
    {
        MotorEncendido = true;
        Console.WriteLine($"Arrancando moto {Marca} {Modelo}: {Cilindrada} cc, {PotenciaMotor} hp.");
    }

    public override void Inspeccionar()
    {
        FechaInspeccion = Reloj.GetLocalNow().DateTime;
        Console.WriteLine($"Inspeccionando motocicleta: {Marca} {Modelo}");
        Console.WriteLine($"Cilindrada: {Cilindrada} cc");
    }

    public void Evaluar(bool aprobado, string observaciones)
    {
        EstaAprobado = aprobado;
        Observaciones = observaciones;
        FechaEvaluacion = Reloj.GetLocalNow().DateTime;
    }
    
    // Paso 3: encadenar sobrecargas; qué entra en la interfaz
    public void Evaluar(bool aprobado){

        Evaluar(aprobado, "Evaluación realizada");

    }
    public void Evaluar(IRegistroInspeccion registro)
    {
       Evaluar(true, "Evaluación realizada");
    }


}