using AutoShop.App.Lecciones;      // una clase por lección del curso (desde la lección 3b en adelante)
using AutoShop.Store;
using AutoShop.Store.Extensions;   // sin este using, los métodos de extensión no aparecen (CS1061)
using System.Reflection;                // ParameterInfo, NullabilityInfoContext (paso 4 de nullables)
using System.Runtime.CompilerServices;  // Unsafe.SizeOf (paso 4 de nullables)
using AutoShop.App.Lecciones.Avanzado;  // curso de programación avanzada

// Curso avanzado: por defecto se ejecutan sus lecciones (o las que se pidan por número).
// Con el argumento "intermedio" se ejecuta todo lo de abajo: las demostraciones del curso intermedio.
if (args is not ["intermedio", ..])
{
    await CursoAvanzado.EjecutarAsync(args);
    return;
}

// Crear vehículos
Moto moto = new(
    "Ducati",
    "Panigale V4",
    300m,
    2,
    215m,
    "Gasolina",
    1103
);

Coche coche = new(
    "BMW",
    "M3",
    250m,
    4,
    480m,
    "Gasolina",
    "Trasera"
);

Triciclo triciclo = new(
    "Trek",
    "Triciclo Infantil",
    25m,
    0.5m,
    "Eléctrico",
    "Recto"
);

// Encapsulamiento: controlar la velocidad
moto.VelocidadActual = 150m;

Console.WriteLine($"Velocidad de la moto: {moto.VelocidadActual} km/h");

// Polimorfismo: utilizar la clase base
List<Vehiculo> vehiculos = new()
{
    moto,
    coche,
    triciclo
};

Console.WriteLine("\n--- Aceleración ---");

foreach (Vehiculo vehiculo in vehiculos)
{
    vehiculo.Acelerar();
}

// Interfaces: trabajar con un contrato común
List<IInspeccionable> inspeccionables = new()
{
    moto,
    coche,
    triciclo
};

Console.WriteLine("\n--- Inspecciones ---");

foreach (IInspeccionable elemento in inspeccionables)
{
    elemento.Inspeccionar();
    Console.WriteLine("----------------------");
}

Document documento = new Document();
((IImprimible)documento).Ejecutar();
((IExportable)documento).Ejecutar();

// Marca y Modelo son init (lección 3, encapsulamiento): se dan al crear el objeto, con un inicializador.
Coche coche2 = new Coche
{
    Marca = "Audi",
    Modelo = "A4",
    Traccion = "Delantera",
};

Console.WriteLine($"\nCoche 2: {coche2.Marca} {coche2.Modelo}, Tracción: {coche2.Traccion}");


// IEvaluable: la evaluación se hace a través de un método, no asignando propiedades
moto.Evaluar(true, "Frenos y luces en buen estado");
Console.WriteLine($"\nMoto: {moto.EstadoEvaluacion()} - {moto.Observaciones}");

// IRegistroInspeccion: acceso por indexador
RegistroInspeccion registro = new();
registro.Agregar("Presión de neumáticos correcta");
registro.Agregar("Aceite por cambiar");
registro[1] = "Aceite cambiado";

Console.WriteLine("\n--- Registro de inspección ---");
for (int i = 0; i < registro.TotalObservaciones; i++)
{
    Console.WriteLine($"{i}: {registro[i]}");
}

// IPieza: una capacidad ajena a la jerarquía Vehiculo
IPieza pieza = new Cuadrado(5m);
Console.WriteLine($"\nCuadrado -> Área: {pieza.Area()}, Perímetro: {pieza.Perimetro()}");


// Paso 1: sobrecarga de métodos (mismo nombre, distintos parámetros)
Console.WriteLine("\n--- Sobrecarga: Suma ---");
// Movido a la clase estática Calculadora (ver paso 1 de static).
Console.WriteLine($"Suma(int, int):       {Calculadora.Suma(2, 3)}");
Console.WriteLine($"Suma(string, string): {Calculadora.Suma("Auto", "Shop")}");


// Paso 2: sobrecarga frente a sobrescritura
// Observa: Acelerar() ejecuta la 
// versión de Moto (dinámico); Acelerar(50m) siempre ejecuta 
// la de Vehiculo (estático, no es virtual).
// Se puede usar un objeto de tipo Vehiculo para referenciar a un objeto de tipo Moto
Vehiculo v1 = moto;
v1.Acelerar();
v1.Acelerar(30m);

IEvaluable e  = moto;
// e.Evaluar(true);   // Paso 3: CS7036, IEvaluable solo conoce Evaluar(bool, string)
moto.Evaluar(true);     // desde Moto sí existe la sobrecarga

// Paso 4: params, reglas de resolución, coste del arreglo
registro.Agregar("A");
registro.Agregar("B", "C", "D");

// Paso 5: la sobrecarga se resuelve por el tipo declarado de la variable
Console.WriteLine("\n--- Paso 5: tipo declarado ---");
Test test = new();
Vehiculo v2 = moto;    // mismo objeto, variable de tipo Vehiculo

test.Revisar(v2);      // "Revisando vehículo": decide el tipo de la variable (Vehiculo)
test.Revisar(moto);    // "Revisando moto": la variable es Moto

// null encaja en Vehiculo y en Moto; el compilador elige Revisar(Moto) por ser más específico.
// Compila, pero lanza NullReferenceException al ejecutarse porque Revisar lee moto.Marca.
// test.Revisar(null!);

// Para ver CS0121: añade Revisar(string texto) en Test.cs y descomenta:
// test.Revisar(null!);            // ❌ CS0121: ambigua entre Revisar(Moto) y Revisar(string)
test.Revisar((string?)null);    // ✅ el cast resuelve la ambigüedad

// Clase abstracta: VehiculoMotorizado define el contrato y el estado común; Camion lo completa
Console.WriteLine("\n--- Clase abstracta: VehiculoMotorizado ---");
// VehiculoMotorizado vm = new VehiculoMotorizado(...);   // ❌ CS0144: no se puede crear una instancia de una clase abstracta

Camion camion = new("Volvo", "FH16", 120m, 750m, "Diésel", 18000m, 3);
camion.Arrancar();                 // implementación obligatoria del método abstracto
camion.Cargar(12000m);
camion.Acelerar();                 // override: decide según la carga
camion.Inspeccionar();

// Polimorfismo con la base abstracta: la variable es abstracta, el objeto es concreto
VehiculoMotorizado motorizado = camion;
motorizado.Apagar();               // método concreto heredado de la clase abstracta
Console.WriteLine($"Motor encendido: {motorizado.MotorEncendido}");

// Paso 1 (abstract): Vehiculo es abstracta; Tipo y DetalleEspecifico los aporta cada derivada
Console.WriteLine("\n--- Vehiculo abstracta: MostrarInformacion ---");
// Vehiculo generico = new Vehiculo();   // ❌ CS0144: Vehiculo es abstracta

List<Vehiculo> flota = new() { moto, coche, triciclo, camion };
foreach (Vehiculo v in flota)
{
    Console.WriteLine(v.MostrarInformacion());   // método concreto de la base que llama a miembros abstractos
}

// Paso 2 (abstract): Pieza es abstracta e implementa IPieza; cada figura sobrescribe Area y Perimetro
Console.WriteLine("\n--- Pieza abstracta ---");
List<Pieza> piezas = new() { new Cuadrado(3m), new Rectangulo(4m, 2.5m) };
foreach (Pieza p in piezas)
{
    Console.WriteLine(p.Describir());   // código común de la clase abstracta
}
// ((Cuadrado)piezas[0]).Lado = -5;     // ❌ CS0200: Lado es de solo lectura
// new Cuadrado(-5m);                    // compila, pero lanza ArgumentOutOfRangeException

// Paso 3 (abstract): toda la flota motorizada hereda de VehiculoMotorizado
Console.WriteLine("\n--- VehiculoMotorizado: Arrancar ---");
List<VehiculoMotorizado> motorizados = new() { moto, coche, triciclo, camion };
foreach (VehiculoMotorizado m in motorizados)
{
    m.Arrancar();   // abstracto en la base: cada vehículo tiene su versión
}
// Camion.Arrancar() es sealed override: ver el caso 8 del laboratorio (CS0239).

// ============================================================================
// static: miembros que pertenecen a la CLASE, no a cada objeto
// ============================================================================

// Paso 1 (static): clase estática, se usa sin new
Console.WriteLine("\n--- static: clase estática Calculadora ---");
Console.WriteLine($"Calculadora.Suma(1, 2) = {Calculadora.Suma(1, 2)}");
Console.WriteLine($"Velocidad máxima de la moto: {moto.VelocidadMaxima} km/h = {Calculadora.KmhAMph(moto.VelocidadMaxima)} mph");

// Paso 2 (static): la validación compartida vive en una sola clase estática
try
{
    camion.Cargar(-10m);
}
catch (ArgumentOutOfRangeException ex)
{
    Console.WriteLine($"Validar.MayorQueCero: {ex.Message}");
}

// Paso 3 (static): miembro estático en una clase normal. Una sola copia compartida.
Console.WriteLine("\n--- static: contador compartido en Vehiculo ---");
Console.WriteLine(Vehiculo.Resumen());            // se llama con la clase...
// Console.WriteLine(moto.Resumen());             // ❌ CS0176: ...no con un objeto
_ = new Moto("Honda", "CB500", 180m, 2, 47m, "Gasolina", 471);
Console.WriteLine($"Tras crear otra moto: {Vehiculo.TotalCreados}");   // sube en 1 para TODOS

// ============================================================================
// Extension methods: añadir métodos a un tipo sin modificarlo ni heredar de él
// ============================================================================

// Paso 1 (extension): extender un tipo que NO es nuestro (string)
Console.WriteLine("\n--- Extension methods ---");
string marcaEnMinusculas = "ducati";
Console.WriteLine(marcaEnMinusculas.PrimeraMayuscula());              // se lee como si fuera de string
Console.WriteLine(StringExtensions.PrimeraMayuscula("ducati"));       // es exactamente la misma llamada
Console.WriteLine($"Vacío seguro: '{"".PrimeraMayuscula()}'");

// Paso 2 (extension): extender nuestros tipos e interfaces
Console.WriteLine($"{coche.Marca}: {coche.VelocidadMaximaMph()} mph, deportivo: {coche.EsDeportivo()}");
Console.WriteLine($"Más rápido de la flota: {flota.MasRapido()?.Marca}");
new List<IInspeccionable> { triciclo }.InspeccionarTodos();

// Paso 3 (extension): propiedades de extensión (C# 14)
camion.Cargar(6000m);                 // ya llevaba 12000 de 18000
Console.WriteLine($"Camión al {camion.PorcentajeCarga}%, lleno: {camion.EstaLleno}");

// ============================================================================
// Tipos anónimos: clases sin nombre que el compilador genera por nosotros
// ============================================================================

// Paso 1 (anónimos): proyección. De cada vehículo quiero SOLO unos datos,
// sin crear una clase FichaVehiculo que usaría en una sola línea.
Console.WriteLine("\n--- Tipos anónimos: proyección de la flota ---");

var fichas = flota.Select(v => new
{
    v.Tipo,                        // nombre inferido: la propiedad se llama Tipo
    v.Marca,                       // nombre inferido: Marca
    Mph = v.VelocidadMaximaMph(),  // expresión: aquí el nombre es obligatorio (sin él, CS0746)
});

foreach (var ficha in fichas)      // 'var' es obligatorio: el tipo no tiene nombre que escribir
{
    Console.WriteLine($"{ficha.Tipo,-9} {ficha.Marca,-8} {ficha.Mph,6} mph");
}

// El compilador genera ToString(): muestra todas las propiedades.
Console.WriteLine(fichas.First());

// Paso 2 (anónimos): agrupar por una CLAVE COMPUESTA (varios datos a la vez).
// Funciona porque el compilador genera Equals y GetHashCode POR VALOR:
// la clave de la moto y la del coche son objetos distintos, pero con los mismos valores
// { TipoCombustible = Gasolina, Deportivo = True }, así que caen en el mismo grupo.
Console.WriteLine("\n--- Tipos anónimos: agrupar por clave compuesta ---");

var grupos = motorizados
    .GroupBy(v => new { v.TipoCombustible, Deportivo = v.EsDeportivo() })   // clave anónima
    .Select(g => new                                                       // resultado anónimo
    {
        g.Key.TipoCombustible,
        g.Key.Deportivo,
        Cantidad = g.Count(),
        Marcas = string.Join(", ", g.Select(v => v.Marca)),
    });

foreach (var grupo in grupos)
{
    Console.WriteLine($"{grupo.TipoCombustible,-9} deportivo: {grupo.Deportivo,-5} → {grupo.Cantidad}: {grupo.Marcas}");
}

// La prueba de la igualdad por valor: dos objetos distintos, mismos datos.
var claveA = new { TipoCombustible = "Gasolina", Deportivo = true };
var claveB = new { TipoCombustible = "Gasolina", Deportivo = true };
Console.WriteLine($"claveA.Equals(claveB): {claveA.Equals(claveB)}");   // True: compara valores
Console.WriteLine($"claveA == claveB:      {claveA == claveB}");        // False: == compara referencias

// Paso 3 (anónimos): qué genera el compilador por dentro.
Console.WriteLine("\n--- Tipos anónimos: por dentro ---");

var oferta = new { Marca = "BMW", Precio = 85000m };

// a) Es una clase de verdad, con un nombre que tú no puedes escribir (empieza por '<').
//    internal sealed y genérica: un parámetro de tipo por propiedad.
Type tipoOferta = oferta.GetType();
Console.WriteLine($"Nombre real: {tipoOferta.Name}");
Console.WriteLine($"Clase: {tipoOferta.IsClass}, sealed: {tipoOferta.IsSealed}, public: {tipoOferta.IsPublic}");

// b) Inmutable: las propiedades solo tienen get.
// oferta.Precio = 80000m;                     // ❌ CS0200: la propiedad es de solo lectura
// Para "cambiar" un dato se crea una COPIA con 'with' (C# 10+); el original no cambia.
var rebajada = oferta with { Precio = 79900m };
Console.WriteLine($"Original: {oferta}");
Console.WriteLine($"Copia:    {rebajada}");

// c) Mismos nombres + mismos tipos + mismo ORDEN = el compilador reutiliza la MISMA clase.
var otraOferta = new { Marca = "Audi", Precio = 62000m };
var alReves = new { Precio = 62000m, Marca = "Audi" };
Console.WriteLine($"oferta y otraOferta, mismo tipo: {tipoOferta == otraOferta.GetType()}");   // True
Console.WriteLine($"oferta y alReves, mismo tipo:    {tipoOferta == alReves.GetType()}");      // False: otro orden
oferta = otraOferta;                       // ✅ compila: son del mismo tipo
// oferta = alReves;                       // ❌ CS0029: otro orden, otro tipo

// Paso 4 (anónimos): sacar un tipo anónimo del método donde nace.
// El tipo no tiene nombre, así que no se puede escribir como parámetro. El artículo propone 'dynamic'.
Console.WriteLine("\n--- Tipos anónimos: dynamic frente a record ---");

var anonimo = new { Tipo = "Coche", Marca = "BMW", Mph = 155.3m };

// a) dynamic en el MISMO ensamblado: funciona...
Console.WriteLine($"Mismo ensamblado: {MarcaLocal(anonimo)}");

// ...pero un nombre mal escrito compila igual y solo falla al ejecutar.
try
{
    Console.WriteLine(MarcaMalEscrita(anonimo));
}
catch (Microsoft.CSharp.RuntimeBinder.RuntimeBinderException ex)
{
    Console.WriteLine($"Nombre mal escrito → {ex.GetType().Name}: {ex.Message}");
}

// b) dynamic en OTRO ensamblado (AutoShop.Store): falla aunque Marca exista.
try
{
    Console.WriteLine(Reportes.MarcaDesdeDinamico(anonimo));
}
catch (Microsoft.CSharp.RuntimeBinder.RuntimeBinderException ex)
{
    Console.WriteLine($"Otro ensamblado   → {ex.GetType().Name}: {ex.Message}");
}

// c) La solución: un tipo con nombre (record). El compilador lo comprueba todo.
ResumenVehiculo resumen = coche.ToResumen();
Console.WriteLine(Reportes.Linea(resumen));
Console.WriteLine(resumen);                                    // ToString generado, como el anónimo
Console.WriteLine($"record == por valor: {resumen == coche.ToResumen()}");   // True (el anónimo daba False)
// Reportes.Linea(anonimo);                // ❌ CS1503: un tipo anónimo no se convierte en ResumenVehiculo

// La proyección del paso 1, ahora con nombre: se puede devolver, guardar o pasar a Store.
List<ResumenVehiculo> resumenes = flota.Select(v => v.ToResumen()).ToList();
Console.WriteLine($"Resúmenes con nombre: {resumenes.Count}");

// Funciones locales con dynamic (van aquí, dentro de las instrucciones de nivel superior).
static string MarcaLocal(dynamic dato) => (string)dato.Marca;
static string MarcaMalEscrita(dynamic dato) => (string)dato.Marka;   // compila: dynamic no se comprueba

// ============================================================================
// Tipos nullables: T? permite que un tipo de VALOR (int, decimal, DateTime...) sea null
// ============================================================================

// Paso 1 (nullables): una moto recién creada todavía no tiene fecha de evaluación.
Console.WriteLine("\n--- Tipos nullables: FechaEvaluacion ---");
Moto motoNueva = new("Yamaha", "MT-07", 214m, 2, 73m, "Gasolina", 689);

Console.WriteLine($"¿Evaluada? {motoNueva.FueEvaluada}");              // False: FechaEvaluacion es null
Console.WriteLine($"Estado: {motoNueva.EstadoEvaluacion()}");           // Pendiente de evaluación
// DateTime fecha = motoNueva.FechaEvaluacion;                          // ❌ CS0266 (DateTime? no se convierte solo en DateTime) + CS8629 (puede ser null)

motoNueva.Evaluar(true, "Revisión de los 1000 km");

Console.WriteLine($"¿Evaluada? {motoNueva.FueEvaluada}");              // True
if (motoNueva.FechaEvaluacion.HasValue)
{
    DateTime fecha = motoNueva.FechaEvaluacion.Value;                   // patrón del artículo: HasValue y luego Value
    Console.WriteLine($"Evaluada el {fecha:dd/MM/yyyy}");
}
Console.WriteLine($"Estado: {motoNueva.EstadoEvaluacion()}");

// Paso 2 (nullables): un método que puede no tener resultado devuelve int?.
Console.WriteLine("\n--- Tipos nullables: BuscarIndice devuelve int? ---");
int? indiceAceite = registro.BuscarIndice("aceite");    // 1: "Aceite cambiado"
int? indiceFrenos = registro.BuscarIndice("frenos");    // null: no hay ninguna observación de frenos

// a) HasValue / Value: el patrón del artículo.
if (indiceAceite.HasValue)
{
    Console.WriteLine($"Aceite en la posición {indiceAceite.Value}: {registro[indiceAceite.Value]}");
}

// b) Patrón 'is int': comprueba y extrae el valor en un solo paso (más corto que HasValue + Value).
Console.WriteLine(indiceFrenos is int posicion
    ? $"Frenos: {registro[posicion]}"
    : "Frenos: sin observaciones");

// c) ?? (operador de fusión de null): "si es null, usa este otro valor".
int posicionSegura = indiceFrenos ?? -1;
Console.WriteLine($"indiceFrenos ?? -1 = {posicionSegura}");

// d) GetValueOrDefault(): si es null devuelve el valor por defecto del tipo (0 para int)...
Console.WriteLine($"GetValueOrDefault() = {indiceFrenos.GetValueOrDefault()}, GetValueOrDefault(99) = {indiceFrenos.GetValueOrDefault(99)}");
// ...cuidado: 0 también es una posición válida. Por eso aquí es mejor ?? -1 o 'is int'.

// e) ??= : asigna SOLO si la variable es null (útil para "el primero que encuentre").
int? primeraAlerta = null;
primeraAlerta ??= registro.BuscarIndice("neumáticos");   // era null → se asigna 0
primeraAlerta ??= registro.BuscarIndice("aceite");       // ya tiene valor → no cambia
Console.WriteLine($"Primera alerta: posición {primeraAlerta}");

// f) Value sobre un null.
// En ESTE proyecto, indiceFrenos.Value ni siquiera compila: el análisis de flujo sabe que aquí
// es null y avisa con CS8629, que TreatWarningsAsErrors convierte en error. El artículo no lo cuenta.
// Con '!' (operador que perdona el null) le dices al compilador "confía en mí"... y falla al ejecutar.
try
{
    Console.WriteLine(indiceFrenos!.Value);
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"indiceFrenos.Value → {ex.GetType().Name}");
}

// Paso 3 (nullables): sorpresas con operadores, bool? y object.
Console.WriteLine("\n--- Tipos nullables: sorpresas ---");
Moto motoSinEvaluar = new("KTM", "Duke 390", 167m, 2, 44m, "Gasolina", 373);

// a) Operadores elevados: si un operando es null, el resultado es null.
int? dias = motoSinEvaluar.DiasDesdeEvaluacion;                  // null: nunca evaluada
Console.WriteLine($"Días desde la evaluación: {dias?.ToString() ?? "null"}");
Console.WriteLine($"dias + 1 es null: {(dias + 1) is null}");

// b) La trampa: con null, TODAS las comparaciones <, >, <=, >= dan false.
//    "Si han pasado más de 30 días, revisar" NO detecta una moto que nunca se evaluó.
Console.WriteLine($"dias > 30:  {dias > 30}");                   // False
Console.WriteLine($"dias <= 30: {dias <= 30}");                  // False también: ni una cosa ni la otra
bool necesitaRevision = dias is null || dias > 30;               // ✅ tratar el null explícitamente
Console.WriteLine($"¿Necesita revisión? {necesitaRevision}");
// == y != sí funcionan como esperas: dias == null es True.

// c) bool? tiene lógica de TRES valores: true, false y null ("todavía no se sabe").
bool? frenosOk = null;                                           // inspección pendiente
bool? lucesOk = true;
bool? lucesMal = false;
Console.WriteLine($"frenos (null) & luces (true)  = {(frenosOk & lucesOk)?.ToString() ?? "null"}");   // null: depende de los frenos
Console.WriteLine($"frenos (null) & luces (false) = {frenosOk & lucesMal}");                        // False: ya falla una
Console.WriteLine($"frenos (null) | luces (true)  = {frenosOk | lucesOk}");                         // True: ya vale una
// if (frenosOk) { }                       // ❌ CS0266: un bool? no vale como condición → if (frenosOk == true)

// d) Al convertir a object (boxing) el Nullable desaparece:
//    sin valor → una referencia null; con valor → un int normal en caja.
// object? y no object: el compilador sabe que el boxing de un int? puede dar null (con object, CS8600).
object? cajaVacia = indiceFrenos;
object? cajaLlena = indiceAceite;
Console.WriteLine($"object de int? null: {(cajaVacia is null ? "null" : cajaVacia.GetType().Name)}");
Console.WriteLine($"object de int? 1:    {cajaLlena?.GetType().Name}");     // Int32, no Nullable<Int32>

// Paso 4 (nullables): '?' significa DOS cosas distintas según el tipo.
//   int?, DateTime?  (tipos de VALOR)      → otro tipo real: System.Nullable<T>, un struct con HasValue + valor.
//   string?, Vehiculo? (tipos de REFERENCIA) → el MISMO tipo; '?' solo es una anotación para el compilador
//                                              (activada con <Nullable>enable</Nullable> en Directory.Build.props).
Console.WriteLine("\n--- Tipos nullables: valor frente a referencia ---");

// a) Tipo de valor: int? NO es int.
Console.WriteLine($"typeof(int?) == typeof(int): {typeof(int?) == typeof(int)}");                 // False
Console.WriteLine($"typeof(int?).Name: {typeof(int?).Name}, tipo de dentro: {Nullable.GetUnderlyingType(typeof(int?))?.Name}");

// Lo que cuesta en memoria: el valor + un bool HasValue, redondeado por alineación.
Console.WriteLine($"Tamaño int: {Unsafe.SizeOf<int>()} B → int?: {Unsafe.SizeOf<int?>()} B");
Console.WriteLine($"Tamaño DateTime: {Unsafe.SizeOf<DateTime>()} B → DateTime?: {Unsafe.SizeOf<DateTime?>()} B");
Console.WriteLine($"Tamaño decimal: {Unsafe.SizeOf<decimal>()} B → decimal?: {Unsafe.SizeOf<decimal?>()} B");

// b) En tu proyecto: Moto.FechaEvaluacion (paso 1) es de verdad Nullable<DateTime>.
Type tipoFecha = typeof(Moto).GetProperty(nameof(Moto.FechaEvaluacion))!.PropertyType;
Console.WriteLine($"Moto.FechaEvaluacion → {tipoFecha.Name}<{Nullable.GetUnderlyingType(tipoFecha)?.Name}>");

// c) Tipo de referencia: el '?' de Test.Revisar(string?) y de MasRapido() → Vehiculo? NO cambia el tipo.
//    El compilador lo guarda como un atributo ([Nullable]) que solo él lee para avisarte.
NullabilityInfoContext nulabilidad = new();

ParameterInfo parametroTexto = typeof(Test).GetMethod(nameof(Test.Revisar), [typeof(string)])!.GetParameters()[0];
Console.WriteLine($"Test.Revisar(string? texto) → tipo real: {parametroTexto.ParameterType.Name}, anotación: {nulabilidad.Create(parametroTexto).ReadState}");

ParameterInfo retornoMasRapido = typeof(VehiculoExtensions).GetMethod(nameof(VehiculoExtensions.MasRapido))!.ReturnParameter;
Console.WriteLine($"MasRapido() → Vehiculo?    → tipo real: {retornoMasRapido.ParameterType.Name}, anotación: {nulabilidad.Create(retornoMasRapido).ReadState}");

// typeof(string?)                        // ❌ CS8639: typeof no admite un tipo de referencia anotado: no es otro tipo

// d) Consecuencia práctica:
//    - int? se comprueba SIEMPRE, también al ejecutar (Value lanza InvalidOperationException).
//    - string? solo se comprueba AL COMPILAR (avisos CS86xx). Al ejecutar, un string puede ser null
//      igualmente si viene de código sin anotar o se fuerza con '!'.

// ============================================================================
// Lecciones en su propio archivo (carpeta Lecciones/).
// Program.cs ya era muy largo: a partir de aquí cada lección del curso vive en una clase
// LeccionNN<Tema> con un método Ejecutar() y su propio laboratorio de errores comentado.
// ============================================================================
Leccion03Encapsulamiento.Ejecutar();
Leccion05Sealed.Ejecutar();
Leccion12Excepciones.Ejecutar();
Leccion13OperadorTernario.Ejecutar();
Leccion14Dynamic.Ejecutar();
Leccion15Generics.Ejecutar();
Leccion16Indexers.Ejecutar();
await Leccion18Mock.EjecutarAsync();
Leccion19Linq.Ejecutar();
Leccion20Regex.Ejecutar();
Leccion21Tuplas.Ejecutar();
Leccion22OperadorImplicito.Ejecutar();
Leccion23ValorYReferencia.Ejecutar();
Leccion24ComprobarNulos.Ejecutar();
Leccion25Colas.Ejecutar();
Leccion26Stack.Ejecutar();
Leccion27Listas.Ejecutar();
Leccion28Diccionarios.Ejecutar();
Leccion29PriorityQueue.Ejecutar();
await Leccion30DoblesDePrueba.EjecutarAsync();
Leccion31Flags.Ejecutar();
await Leccion32AsignacionCondicionalNula.EjecutarAsync();
Leccion33ExtensionMembers.Ejecutar();
Leccion34FieldKeyword.Ejecutar();
Leccion35PrimaryConstructors.Ejecutar();
Leccion36CentralPackageManagement.Ejecutar();

// ============================================================================
// Paso 4 (abstract): laboratorio de errores
// Descomenta UN caso cada vez, ejecuta `dotnet build` y lee el error.
// Después vuelve a comentarlo. Los códigos están comprobados con este proyecto.
// Las clases pueden declararse aquí: en un Program.cs con instrucciones de nivel
// superior, los tipos van siempre DESPUÉS de las instrucciones.
// ============================================================================

// --- 1 · CS0144: no se puede crear una instancia de un tipo abstracto ---
// Vehiculo generico = new Vehiculo();
// Por qué: Vehiculo está incompleta (le faltan Tipo y DetalleEspecifico). Usa una derivada concreta.

// --- 2 · CS0534: la derivada no implementa un miembro abstracto heredado ---
// class Patinete : VehiculoMotorizado
// {
//     public Patinete() : base("Xiaomi", "Pro 2", 25m, 2, 0.4m, "Eléctrico") { }
//     public override string Tipo => "Patinete";
//     protected override string DetalleEspecifico() => "plegable";
//     public override void Inspeccionar() { }
//     // Falta: public override void Arrancar()
// }
// Por qué: una clase concreta tiene que cumplir TODOS los abstract de su cadena de herencia.
// Solución: implementar Arrancar(), o declarar Patinete como abstract y pasar la obligación.

// --- 3 · CS0507: un override no puede cambiar el modificador de acceso ---
// class Patinete : VehiculoMotorizado
// {
//     public Patinete() : base("Xiaomi", "Pro 2", 25m, 2, 0.4m, "Eléctrico") { }
//     public override string Tipo => "Patinete";
//     public override string DetalleEspecifico() => "plegable";   // en la base es protected
//     public override void Inspeccionar() { }
//     public override void Arrancar() { }
// }
// Por qué: es el error del artículo (protected abstract en la base, public override en la derivada).

// --- 4 · CS0418: un tipo abstracto no puede ser sealed ni static ---
// abstract sealed class Plantilla { }
// Por qué: abstract exige heredar para completarla; sealed prohíbe heredar. Se contradicen.

// --- 5 · CS0513: un miembro abstract solo puede estar en una clase abstract ---
// class Taller
// {
//     public abstract void Reparar();
// }
// Por qué: si Taller fuera concreta, se podría hacer new Taller() y llamar a un método sin código.

// --- 6 · CS0500: un miembro abstract no puede tener cuerpo ---
// abstract class Taller
// {
//     public abstract void Reparar() { }
// }
// Por qué: si quieres un comportamiento por defecto que se pueda cambiar, usa virtual, no abstract.

// --- 7 · CS0509: no se puede heredar de una clase sealed ---
// class Deportivo : Coche { }

// --- 8 · CS0239: no se puede sobrescribir un método sealed override ---
// class CamionArticulado : Camion
// {
//     public CamionArticulado() : base("Scania", "R500", 110m, 500m, "Diésel", 40000m, 5) { }
//     public override void Arrancar() { }   // Camion.Arrancar() es sealed override
// }

// ============================================================================
// Paso 4 (static): laboratorio de errores
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados.
// ============================================================================

// --- 1 · CS0712: no se puede crear una instancia de una clase estática ---
// new Calculadora();
// Por qué: una clase estática no tiene objetos; sus miembros se usan con Calculadora.Xxx.

// --- 2 · CS0723: no se puede declarar una variable de tipo estático ---
// Calculadora calc = null!;
// Por qué: si no puede haber objetos, una variable de ese tipo no tendría nada que guardar.

// --- 3 · CS0708: una clase estática no puede tener miembros de instancia ---
// static class Conversor
// {
//     public decimal Factor() => 1.6m;   // falta static
// }

// --- 4 · CS0710: una clase estática no puede tener constructores de instancia ---
// static class Conversor
// {
//     public Conversor() { }
// }
// Ojo: un constructor ESTÁTICO sí está permitido (se ejecuta una vez, antes del primer uso):
// static class Conversor { public static decimal Factor; static Conversor() { Factor = 1.6m; } }

// --- 5 · CS0709: no se puede heredar de una clase estática ---
// class CalculadoraCientifica : Calculadora { }
// Por qué: una clase estática es abstract + sealed en IL: no se instancia ni se hereda.
// Sin herencia tampoco hay virtual/override: no hay polimorfismo con miembros estáticos.

// --- 6 · CS0120: desde un miembro estático no se accede a miembros de instancia ---
// class Taller
// {
//     public string Nombre = "Central";
//     public static string Saludo() => $"Taller {Nombre}";   // ¿el Nombre de qué taller?
// }
// Por qué: un método estático no recibe 'this'. Solución: pasar el objeto como parámetro.

// --- 7 · CS0176: a un miembro estático no se accede mediante un objeto ---
// moto.Resumen();
// Por qué: Resumen pertenece a la clase. Correcto: Vehiculo.Resumen().

// ============================================================================
// Paso 4 (extension): laboratorio de errores y sorpresas
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados.
// ============================================================================

// --- 1 · CS1106: el método de extensión debe estar en una clase estática NO genérica ---
// class TextoExtensions { public static string Gritar(this string s) => s.ToUpper() + "!"; }
// (static class TextoExtensions<T> { ... } da el mismo CS1106)

// --- 2 · CS1100: 'this' solo puede ir en el PRIMER parámetro ---
// static class TextoExtensions { public static string Repetir(int veces, this string s) => s; }

// --- 3 · CS1109: la clase de extensiones no puede estar anidada en otra clase ---
// class Taller { public static class TextoExtensions { public static string Gritar(this string s) => s; } }

// --- 4 · CS1061: sin el 'using AutoShop.Store.Extensions;' de arriba ---
// Comenta ese using y compila: "ducati".PrimeraMayuscula() deja de existir.
// Por qué: el compilador solo busca extensiones en los namespaces importados.

// --- 5 · CS0117: una extensión no ve lo privado ni lo protegido ---
// static class VehiculoPrivado { public static int Real(this Vehiculo v) => Vehiculo._totalCreados; }
// Por qué: es un método estático de OTRA clase; para el compilador es código externo. (Y desde otro ensamblado lo privado ni aparece: CS0117, no CS0122.)

// --- 6 · Sorpresa (sin error): el método de instancia GANA a la extensión ---
// Si añades a VehiculoExtensions: public static void Acelerar(this Vehiculo v) => Console.WriteLine("ext");
// moto.Acelerar() sigue llamando a Moto.Acelerar(). La extensión solo se usa si el tipo
// NO tiene un método aplicable con ese nombre: no se puede "sobrescribir" con extensiones.

// --- 7 · Sorpresa (sin error): se puede llamar sobre null ---
// string? nada = null;
// nada.PrimeraMayuscula();   // NO lanza NullReferenceException: devuelve null (la comprobamos dentro).
// Por qué: es una llamada estática, PrimeraMayuscula(null); no hay callvirt que compruebe el objeto.

// ============================================================================
// Paso 5 (anónimos): laboratorio de errores
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados.
// Los nombres (prueba, a1...) no coinciden con variables de arriba, para no mezclar
// el error buscado con CS0136 (nombre ya usado en este ámbito).
// ============================================================================

// --- 1 · CS0200: las propiedades de un tipo anónimo son de solo lectura ---
// var prueba = new { moto.Marca, moto.VelocidadMaxima };
// prueba.VelocidadMaxima = 320m;
// Solución: crear una copia con  prueba with { VelocidadMaxima = 320m }

// --- 2 · CS0828: null no tiene tipo, el compilador no puede inferir la propiedad ---
// var prueba = new { moto.Marca, Observaciones = null };
// Solución: darle tipo →  Observaciones = (string?)null

// --- 3 · CS0828: tampoco una lambda ni un método void (no son valores con tipo) ---
// var prueba = new { Calcular = () => 1 };
// var prueba = new { Resultado = moto.Acelerar() };          // Acelerar() es void
// Las lambdas no tienen tipo propio; asigna un tipo explícito:  Calcular = (Func<int>)(() => 1)

// --- 4 · CS0746: con una llamada a método el nombre no se puede inferir ---
// var prueba = new { moto.Marca, moto.VelocidadMaximaMph() };
// Solución: nombrarla →  Mph = moto.VelocidadMaximaMph()
// (Solo se infiere el nombre de propiedades y campos: moto.Marca → Marca)

// --- 5 · CS0833: dos propiedades con el mismo nombre ---
// var prueba = new { moto.Marca, Marca = "Ducati" };

// --- 6 · CS0029: mismas propiedades en otro orden = otro tipo ---
// var a1 = new { moto.Marca, moto.Modelo };
// a1 = new { moto.Modelo, moto.Marca };

// --- 7 · CS1061: un nombre mal escrito se detecta AL COMPILAR (con var, no con dynamic) ---
// var prueba = new { moto.Marca };
// Console.WriteLine(prueba.Marka);
// Compara con el paso 4: con dynamic el mismo error solo aparece al ejecutar.

// --- 8 · CS1503: un tipo anónimo no se convierte en un tipo con nombre ---
// Reportes.Linea(new { Tipo = "Moto", Marca = "Ducati", Mph = 186.4m });
// Aunque coincidan nombres y tipos con ResumenVehiculo. Solución: moto.ToResumen()

// --- 9 · CS0825: 'var' solo vale para variables locales ---
// class Concesionario
// {
//     private var _oferta = new { Marca = "BMW", Precio = 85000m };
// }
// Por qué: un campo necesita un tipo escrito, y el tipo anónimo no tiene nombre.
// Por eso un tipo anónimo no puede ser campo, propiedad, parámetro ni retorno: se queda
// dentro del método donde nace. Para sacarlo → record (paso 4).

// ============================================================================
// Paso 5 (nullables): laboratorio de errores
// Descomenta UN caso cada vez y ejecuta `dotnet build`. Códigos comprobados en este proyecto.
// Recuerda: con TreatWarningsAsErrors, los AVISOS de nulabilidad (CS86xx) también son errores.
// ============================================================================

// --- 1 · CS0037: un tipo de valor normal no acepta null ---
// int cilindradaLab = null;
// Solución: int? cilindradaLab = null;

// --- 2 · CS0266 (+ CS8629): int? no se convierte solo en int ---
// int posicionLab = registro.BuscarIndice("aceite");
// Por qué: BuscarIndice puede devolver null y un int no puede guardarlo.
// Soluciones: ?? -1   ·   .GetValueOrDefault()   ·   is int p   ·   (int) con cast (lanza si es null)

// --- 3 · CS1955: HasValue es una propiedad, no un método (el error del artículo) ---
// if (indiceAceite.HasValue()) { }

// --- 4 · CS8629: leer .Value cuando el compilador sabe que puede ser null ---
// int diasLab = motoSinEvaluar.DiasDesdeEvaluacion.Value;
// Por qué: el análisis de flujo no ve ningún HasValue antes. Compruébalo primero o usa ??.

// --- 5 · CS8600: null en una referencia NO anotada ---
// string marcaLab = null;
// Console.WriteLine(marcaLab);
// Solución: string? marcaLab = null;  (o darle un valor real)

// --- 6 · CS8625: pasar null a un parámetro que no lo acepta ---
// motoNueva.Evaluar(true, null);
// Evaluar(bool, string) declara string, no string?: el contrato dice "aquí no quiero null".

// --- 7 · CS8602: usar una referencia que puede ser null ---
// Vehiculo? rapidoLab = flota.MasRapido();
// Console.WriteLine(rapidoLab.Marca);
// Soluciones: rapidoLab?.Marca   ·   if (rapidoLab is not null) { ... }

// --- 8 · CS0453: Nullable<T> solo existe para tipos de VALOR ---
// Nullable<string> textoLab = null;
// _ = textoLab;
// Por qué: string ya es una referencia y puede ser null; string? es solo una anotación (paso 4).
