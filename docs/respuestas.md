# Respuestas de la entrega final · Innovation Hub

## 1. Arquitectura de una petición

Para entender cómo funciona una petición dentro de mi proyecto, voy a tomar como ejemplo el proceso de creación de una solicitud para participar en una iniciativa.

Cuando un usuario completa el formulario en React y presiona el botón para enviar su solicitud, el frontend realiza una petición HTTP de tipo `POST` hacia el endpoint `/api/iniciativas/{id}/solicitudes`. En esa petición se envía el identificador de la iniciativa (en la ruta), la información del formulario y el token Bearer, que permite identificar al usuario que está realizando la operación.

Ahora bien, ¿qué sucede cuando esa petición llega al servidor?

Aquí es donde entra en juego ASP.NET Core. Este framework recibe la petición y busca el endpoint correspondiente. En mi caso, la solicitud llega al controlador `IniciativasController`, que funciona como punto de entrada para las operaciones relacionadas con las iniciativas.

El controlador recibe el servicio mediante inyección de dependencias a través del constructor. En palabras más sencillas, no necesita crear el servicio manualmente, sino que ASP.NET Core se encarga de proporcionárselo. Su responsabilidad es recibir la petición, delegar el trabajo al servicio y convertir el resultado en una respuesta HTTP.

Lo podemos ver en el siguiente fragmento de `IniciativasController.cs`:

```csharp
[HttpPost("api/iniciativas/{id}/solicitudes")]
public Task<IResult> CrearSolicitud(string id) => servicio.CrearSolicitud(id).AHttp();
```

Algo que considero importante destacar es que el controlador no contiene la lógica del negocio. Es decir, no se encarga de validar cada dato, comprobar los permisos del usuario ni guardar directamente la información. Esa responsabilidad la delego al servicio, en la parte que está en `Solicitudes.cs`, y así el código queda mejor organizado.

Una vez que el controlador llama al servicio, comienza la parte más interesante del proceso.

Primero, el método `Autenticar` obtiene la identidad del usuario a partir de su sesión. Después, el servicio verifica diferentes condiciones: que la iniciativa exista y sea visible, que todavía permita recibir solicitudes, que el usuario no sea el propietario y que tampoco forme parte del equipo de esa iniciativa.

¿Por qué hago todas estas comprobaciones? Porque no basta con que un usuario pueda enviar información desde el formulario. El servidor también debe asegurarse de que realmente tenga permitido realizar esa operación.

Posteriormente, se valida el contenido del JSON que viene desde React y se convierte en un objeto de tipo `CrearSolicitudDto`.

Aquí aparece un concepto importante: DTO (Data Transfer Object). Formalmente, es un objeto utilizado para transportar información entre diferentes partes de una aplicación. Dicho de una manera más sencilla, es una estructura que me permite definir exactamente cuáles son los datos que necesito recibir o enviar, sin tener que utilizar directamente toda la entidad de la base de datos.

En este caso, el DTO contiene la competencia, el mensaje, el rol y la disponibilidad que seleccionó el usuario. Este fragmento sale de `Solicitudes.cs`:

```csharp
var s = new Solicitud { Iniciativa = i, Solicitante = u };
var datos = ValidarSolicitud(await Cuerpo());
var entrada = new CrearSolicitudDto(datos.Competencia, datos.Mensaje, datos.Rol, datos.Disponibilidad);
await AplicarSolicitud(s, entrada.CompetenciaId, entrada.Mensaje, entrada.Rol, entrada.Disponibilidad);
db.Solicitudes.Add(s);
try { await db.SaveChangesAsync(); }
```

Aquí también se puede observar cómo utilizo Entity Framework Core, o simplemente EF Core.

¿Qué es EF Core?

Formalmente, Entity Framework Core es un ORM (Object-Relational Mapper), es decir, una herramienta que permite relacionar los objetos y clases de C# con las tablas de una base de datos relacional.

En palabras más sencillas, funciona como un intermediario entre mi código y SQL Server. En lugar de tener que escribir manualmente cada consulta SQL para insertar, modificar o consultar información, puedo trabajar directamente con objetos de C#. EF Core se encarga de traducir esas operaciones al lenguaje que entiende la base de datos.

Por ejemplo, cuando utilizo `db.Solicitudes.Add(s)`, estoy indicando que quiero agregar una nueva solicitud. Sin embargo, en ese momento todavía no se ha guardado en la base de datos. Para eso utilizo `SaveChangesAsync()`.

Esta distinción es importante: `Add` registra la entidad como nueva dentro del contexto de EF Core, mientras que `SaveChangesAsync()` ejecuta las operaciones necesarias para persistir los cambios.

Después de guardar la solicitud, confirmo la transacción mediante `CommitAsync()`. Si todo sale correctamente, el servicio construye un DTO con la información de la solicitud creada:

```csharp
await tx.CommitAsync();
return Resultado.Json(new SolicitudCreadaDto(s.PublicId, i.PublicId, u.PublicId,
    s.Mensaje, s.Competencia.PublicId, s.Rol, s.Disponibilidad, s.FechaSolicitud, s.Estado), statusCode: 201);
```

Finalmente, el adaptador HTTP (`AHttp`, en `RespuestaHttp.cs`) transforma ese resultado en una respuesta que el frontend puede interpretar. En este caso, se devuelve el código HTTP `201 Created`, que indica que el recurso se creó correctamente.

También agregué una protección contra solicitudes duplicadas. Si un usuario intenta enviar dos solicitudes pendientes para una misma iniciativa, el índice único filtrado que configuré en `HubDb.cs` hace que SQL Server rechace la segunda. Cuando ocurre ese conflicto, el manejo de errores de `Program.cs` responde con un código `409 Conflict`.

En resumen, entiendo este proceso como una cadena de responsabilidades: React envía la información, ASP.NET Core recibe la petición, el controlador la dirige al servicio, el servicio valida la operación y EF Core se encarga de interactuar con la base de datos.

Referencias: `IniciativasController.cs`, `RespuestaHttp.cs`, `Solicitudes.cs`, `HubDb.cs`, `SolicitudDtos.cs` y `Program.cs`.

## 2. Entity Framework Core

En esta sección quiero profundizar un poco más en EF Core, porque es una de las piezas fundamentales de mi servidor en .NET.

Como mencioné anteriormente, EF Core es un ORM. Esto significa que me permite trabajar con la base de datos utilizando clases y objetos de C#, en lugar de depender exclusivamente de consultas SQL escritas manualmente.

Pero, ¿cómo sabe EF Core qué tablas existen, cuáles son sus relaciones y cómo debe guardar la información?

Para eso utilicé las entidades, el contexto de base de datos y las migraciones.

Empiezo por las migraciones.

¿Qué es una migración?

Formalmente, una migración es un mecanismo que permite versionar y aplicar cambios en el esquema de una base de datos a medida que evoluciona el modelo de la aplicación.

Dicho de una manera más sencilla, es como un historial de los cambios que le voy haciendo a la estructura de la base de datos. Si agrego una tabla, modifico una columna o establezco una nueva relación, EF Core puede generar una migración para reflejar esos cambios en SQL Server.

En mi proyecto, la migración inicial (`20261130145124_Inicial.cs`) define una tabla intermedia llamada `IniciativaCompetencias`. Esta tabla permite relacionar las iniciativas con las competencias que necesitan.

La relación utiliza una llave primaria compuesta:

```csharp
table.PrimaryKey("PK_IniciativaCompetencias", x => new { x.CompetenciaId, x.IniciativaId });
table.ForeignKey(
    name: "FK_IniciativaCompetencias_Competencias_CompetenciaId",
    column: x => x.CompetenciaId,
    principalTable: "Competencias",
    principalColumn: "Id");
```

¿Qué significa esto en términos prácticos?

Una llave primaria es un identificador que permite distinguir de manera única cada registro de una tabla. En este caso, en lugar de utilizar una sola columna, utilizo dos: `CompetenciaId` e `IniciativaId`.

Esto significa que la combinación de ambas identifica un vínculo específico y evita que se repita la misma relación entre una iniciativa y una competencia.

Por otro lado, están las llaves foráneas o `Foreign Keys`.

Formalmente, una llave foránea es una restricción que establece una relación entre una columna de una tabla y una llave de otra tabla.

En palabras más sencillas, sirve para garantizar que una referencia realmente apunte a un registro existente. Por ejemplo, evita que una relación de iniciativa apunte a una competencia que no existe.

Ahora bien, ¿cómo represento estas relaciones dentro de C#?

Aquí entra en juego el modelo de entidades y la configuración de `HubDb`.

La entidad intermedia `IniciativaCompetencia` contiene las dos claves y las propiedades de navegación correspondientes. Estas propiedades permiten que EF Core conozca cómo se relacionan los objetos.

En el contexto de base de datos configuré la relación utilizando `UsingEntity<IniciativaCompetencia>`:

```csharp
model.Entity<Iniciativa>().HasMany(x => x.Competencias).WithMany().UsingEntity<IniciativaCompetencia>(
    right => right.HasOne(x => x.Competencia).WithMany().HasForeignKey(x => x.CompetenciaId).OnDelete(DeleteBehavior.NoAction),
    left => left.HasOne(x => x.Iniciativa).WithMany().HasForeignKey(x => x.IniciativaId).OnDelete(DeleteBehavior.Cascade),
    join => join.HasKey(x => new { x.CompetenciaId, x.IniciativaId }));
```

Puede parecer una configuración bastante extensa, pero si la descompongo es mucho más fácil entenderla:

- `HasMany`: indica que una iniciativa puede tener muchas competencias.
- `WithMany`: indica que una competencia también puede estar relacionada con muchas iniciativas.
- `UsingEntity`: establece que voy a utilizar una entidad intermedia para representar esa relación.
- `HasForeignKey`: indica cuál es la columna que funciona como llave foránea.
- `OnDelete`: define qué sucede con los registros relacionados cuando se elimina un registro principal.
- `HasKey`: establece la llave primaria de la tabla intermedia.

Algo interesante es que no estoy simplemente relacionando dos listas de objetos en memoria. Estoy definiendo cómo debe quedar representada esa relación en SQL Server.

También se puede observar que utilicé diferentes comportamientos de eliminación. Para la iniciativa establecí `DeleteBehavior.Cascade`, mientras que para la competencia utilicé `DeleteBehavior.NoAction`.

En términos sencillos, esto significa que al eliminar una iniciativa se eliminan automáticamente sus vínculos en la tabla intermedia. En cambio, una competencia que está siendo usada por alguna iniciativa no se puede borrar: SQL Server rechaza la operación mientras existan esos vínculos.

### Consultas utilizando EF Core

Otra de las ventajas de EF Core es que me permite construir consultas utilizando LINQ.

¿Qué es LINQ?

Formalmente, Language Integrated Query es una tecnología de .NET que permite consultar diferentes fuentes de datos utilizando una sintaxis integrada en C#.

En palabras más sencillas, es una manera de consultar información sin tener que escribir directamente SQL. Puedo utilizar métodos como `Where`, `Select`, `Any` u `OrderBy` para indicar qué información necesito.

Por ejemplo, en el catálogo de iniciativas tengo un filtro por competencia, en `Iniciativas.cs`:

```csharp
if (Filtro("competenciaId") is { } competencia)
{
    var id = ValidarId(competencia);
    q = q.Where(i => i.Competencias.Any(c => c.PublicId == id));
}
```

Lo que hago aquí es comprobar si una iniciativa tiene alguna competencia cuyo identificador público coincida con el que estoy buscando.

Hay un detalle importante: `Any` no significa que EF Core vaya a traer todas las competencias a memoria. Lo que hace es construir una condición de existencia que se traduce a SQL.

En este caso, la consulta tiene una estructura equivalente a:

```sql
EXISTS (
    SELECT 1
    FROM IniciativaCompetencias
    JOIN Competencias ON ...
    WHERE IniciativaId = ...
    AND PublicId = @id
)
```

Esto me parece interesante porque puedo trabajar con las relaciones desde C# y dejar que EF Core genere la consulta correspondiente.

Además, hay que diferenciar entre construir una consulta y ejecutarla.

Cuando utilizo `Where`, estoy agregando condiciones a la consulta, pero todavía no se ha ejecutado contra SQL Server.

En mi caso:

- `OrderBy()` permite ordenar los resultados.
- `Skip()` y `Take()` permiten implementar la paginación.
- `CountAsync()` ejecuta una consulta para obtener la cantidad de registros.
- `ToListAsync()` ejecuta la consulta y trae los resultados a memoria.

Por eso puse el `Skip()` y el `Take()` antes del `ToListAsync()`: así SQL Server devuelve solamente la página que se pidió. Esto es especialmente útil en catálogos que pueden tener muchos registros, porque no necesito cargar toda la información de una sola vez.

### Actualización de información

EF Core también facilita la actualización de registros existentes.

En mi proyecto, cuando edito una iniciativa, primero cargo la entidad existente y hago los cambios sobre sus propiedades:

```csharp
i.Competencias = await Competencias(datos.Competencias);
i.Titulo = datos.Titulo;
i.Tipo = datos.Tipo;
i.Resumen = datos.Resumen;
i.Descripcion = datos.Descripcion;
```

Aquí ocurre algo que vale la pena explicar.

EF Core mantiene un seguimiento de las entidades que obtiene mediante el contexto. A esto se le conoce como Change Tracking o seguimiento de cambios.

Formalmente, es el mecanismo mediante el cual EF Core registra el estado de las entidades y detecta las modificaciones realizadas sobre ellas.

En palabras más sencillas, EF Core recuerda cómo estaba originalmente el objeto y puede identificar qué propiedades cambiaron.

Por eso, cuando después llamo a `SaveChangesAsync()`, EF Core determina qué operaciones necesita ejecutar en SQL Server.

En mi ejemplo, actualiza las columnas modificadas de la iniciativa y agrega o elimina los registros correspondientes en la tabla intermedia de competencias.

Esto me evita tener que construir manualmente todas las instrucciones SQL necesarias para actualizar cada parte de la información.

Referencias: `HubDb.cs`, `Modelo.cs`, `Iniciativas.cs` y `20261130145124_Inicial.cs`.

## 3. DTOs y entidades

Aunque los DTOs y las entidades pueden parecer estructuras muy similares porque ambos contienen propiedades, en realidad cumplen funciones diferentes dentro de mi aplicación.

Primero, explico qué es una entidad.

### Entidad (Entity)

Formalmente, una entidad representa un objeto del dominio de la aplicación que tiene identidad y cuyo estado puede persistirse en una base de datos.

En palabras más sencillas, es la representación en C# de algo que existe dentro del sistema y sobre lo que necesito guardar información.

Por ejemplo, en Innovation Hub tengo entidades como `Usuario`, `Iniciativa`, `Competencia` y `Solicitud`.

Estas clases contienen las propiedades y relaciones que EF Core necesita para trabajar con la base de datos.

Esta es una parte de la entidad `Solicitud`, en `Modelo.cs`:

```csharp
class Solicitud : Entidad
{
    public int IniciativaId { get; set; }
    public Iniciativa Iniciativa { get; set; } = null!;
    public int SolicitanteId { get; set; }
    public Usuario Solicitante { get; set; } = null!;
    public int CompetenciaId { get; set; }
    public Competencia Competencia { get; set; } = null!;
    public string Mensaje { get; set; } = "";
    public string Rol { get; set; } = "";
    public string Disponibilidad { get; set; } = "";
    public DateTimeOffset FechaSolicitud { get; set; } = DateTimeOffset.UtcNow;
    [MaxLength(10)] public string Estado { get; set; } = "Pendiente";
    public string? ComentarioRespuesta { get; set; }
    public DateTimeOffset? FechaDecision { get; set; }
}
```

Aquí se pueden observar dos tipos de propiedades.

Por un lado, están propiedades como `IniciativaId`, `SolicitanteId` y `CompetenciaId`, que representan las llaves foráneas que se usan para establecer las relaciones en la base de datos.

Por otro lado, están `Iniciativa`, `Solicitante` y `Competencia`, que son propiedades de navegación.

¿Qué significa esto último?

Básicamente, permiten acceder al objeto relacionado sin tener que trabajar únicamente con su identificador numérico.

Por ejemplo, en lugar de tener solamente el número de la iniciativa, puedo acceder al objeto `Iniciativa` y consultar sus propiedades cuando la relación está cargada.

Ahora paso a los DTOs.

### DTO (Data Transfer Object)

Como mencioné anteriormente, un DTO es un objeto utilizado para transportar información entre diferentes capas o componentes de una aplicación.

La diferencia principal es que una entidad representa la información del modelo interno, mientras que un DTO define qué información necesito recibir o entregar en una operación.

En mi caso, cuando creo una solicitud utilizo el siguiente DTO, de `SolicitudDtos.cs`:

```csharp
internal sealed record CrearSolicitudDto(string CompetenciaId, string Mensaje, string Rol, string Disponibilidad);
```

Si lo pienso desde el lado del usuario, estos son precisamente los datos que necesito recibir del formulario para registrar su solicitud.

Pero hay algo interesante: no todos los datos de la solicitud vienen del formulario.

El identificador de la iniciativa se obtiene desde la ruta, el solicitante se identifica mediante la sesión y otros valores, como el estado inicial y la fecha, los asigna el servidor.

Esto es importante porque evita depender de información que el usuario no debería controlar. Por ejemplo, si el `solicitanteId` viniera en el cuerpo, alguien podría mandar una solicitud a nombre de otra persona.

También tengo el DTO de salida:

```csharp
internal sealed record SolicitudCreadaDto(
    string _id, string IniciativaId, string SolicitanteId, string Mensaje, string CompetenciaId,
    string Rol, string Disponibilidad, DateTimeOffset FechaSolicitud, string Estado);
```

Este DTO representa la información que devuelvo al frontend después de crear correctamente la solicitud. La conversión de la entidad a este DTO se hace en el servicio, justo después de confirmar la transacción (es el `return` que mostré en la pregunta 1).

Se puede notar que utilizo identificadores públicos en formato de texto, aunque internamente las relaciones se manejen con identificadores numéricos.

¿Por qué hago esto?

Porque no quiero exponer la estructura interna de mi base de datos al frontend. Además, React ya trabajaba con esos identificadores de texto desde el Avance 2, cuando el servidor usaba MongoDB. Los DTOs me permiten controlar qué información se comparte con otras partes del sistema.

Además, evito devolver directamente una entidad completa. Esto es especialmente importante cuando hay relaciones con otras entidades que contienen información que no debería exponerse.

Por ejemplo, si devolviera directamente la entidad `Solicitud`, al serializarla también podría salir su navegación `Solicitante`, que es un `Usuario` con todas sus propiedades, incluido el hash de su contraseña.

Por eso, considero que utilizar DTOs no es simplemente una cuestión de organización del código, sino también una buena práctica para mantener un contrato claro entre el backend y el frontend.

Referencias: `Modelo.cs`, `SolicitudDtos.cs` y `Solicitudes.cs`.

## 4. Records

En mi proyecto también utilizo `record` para representar los DTOs.

Pero ¿qué es realmente un `record` en C# y por qué lo utilizo?

Formalmente, un `record` es un tipo diseñado para representar datos, con características integradas como igualdad basada en valores y soporte para expresiones de copia mediante `with`. Puede ser de referencia (`record` o `record class`) o de valor (`record struct`); los míos son de referencia.

Dicho de una manera más sencilla, es una alternativa a las clases tradicionales cuando necesito representar información que quiero transportar o comparar como un conjunto de datos.

En mi caso tengo, en `SolicitudDtos.cs`:

```csharp
internal sealed record CrearSolicitudDto(string CompetenciaId, string Mensaje, string Rol, string Disponibilidad);
internal sealed record ActualizarSolicitudDto(string CompetenciaId, string Mensaje, string Rol, string Disponibilidad);
```

Algo que podría llamar la atención es que ambos records tienen exactamente las mismas propiedades.

Entonces, ¿por qué no utilizar uno solo?

Porque representan operaciones diferentes dentro del contrato de mi API. Uno corresponde a la creación de una solicitud y el otro a su actualización.

Aunque actualmente compartan los mismos campos, mantenerlos separados permite que cada operación evolucione de manera independiente si en algún momento necesito recibir información diferente.

Otra característica interesante de los records es que, a partir de la declaración posicional, el compilador genera automáticamente diferentes funcionalidades. Entre ellas:

- Un constructor posicional que permite inicializar sus propiedades.
- Propiedades con `init`, que solo se pueden asignar al construir el objeto o en un inicializador.
- Igualdad basada en los valores de sus propiedades (`Equals`, `GetHashCode`, `==` y `!=`).
- Un método para copiar objetos utilizando `with`.
- Soporte para deconstrucción.
- Un `ToString()` que muestra los valores de sus propiedades.

Por ejemplo, si creo dos `CrearSolicitudDto` con la misma competencia, el mismo mensaje, el mismo rol y la misma disponibilidad, para C# son iguales, aunque sean dos objetos distintos en memoria. Con una clase normal no pasaría: serían diferentes porque se comparan por referencia. Y con `with` puedo crear una copia cambiando solo un valor, por ejemplo el rol, sin modificar el original.

Que sean inmutables significa que, una vez creado el DTO, sus propiedades no se pueden cambiar. Esto me sirve porque el DTO representa los datos que llegaron en la petición y nadie debería alterarlos por el camino.

Hay que aclarar algo: aunque las propiedades generadas tengan `init`, eso no significa que cualquier objeto contenido dentro del record sea completamente inmutable. Por ejemplo, si una propiedad contiene una lista o un arreglo, su contenido todavía podría modificarse.

### ¿Por qué utilizo clases para las entidades y records para los DTOs?

Esta es una diferencia importante dentro de mi implementación.

Las entidades las represento con clases tradicionales porque EF Core necesita trabajar con objetos cuyo estado puede cambiar durante la ejecución de la aplicación.

Por ejemplo, cuando cargo una iniciativa para editarla, modifico propiedades como el título, la descripción o las competencias.

EF Core mantiene el seguimiento de ese objeto y después identifica los cambios para actualizar la base de datos. Si la entidad fuera un record inmutable, no podría modificar ese mismo objeto, y la igualdad por valores tampoco encaja con una entidad, porque dos filas distintas de la base se identifican por su llave aunque tengan los mismos datos.

Los DTOs, por otro lado, funcionan principalmente como estructuras para transportar información entre las diferentes capas del sistema. Por eso, los records me resultan bastante convenientes.

En resumen, no se trata de que los records sean mejores que las clases o viceversa. Cada uno tiene un propósito diferente y en mi proyecto los utilizo según las necesidades de cada parte.

Finalmente, en el listado de solicitudes utilizo una proyección (`ProyectarSolicitud`, en `Solicitudes.cs`) para obtener directamente los datos que necesita el DTO, sin tener que materializar toda la entidad.

Esto ayuda a consultar únicamente la información que necesito y evita cargar datos innecesarios.

Referencias: `SolicitudDtos.cs`, `Modelo.cs` y `Solicitudes.cs`.

## 5. Express y MongoDB frente a ASP.NET Core y SQL Server

Una de las partes interesantes de mi proyecto es que tiene dos implementaciones diferentes del backend: una desarrollada con Express y MongoDB y otra con ASP.NET Core y SQL Server.

Aunque ambas buscan resolver las mismas necesidades del sistema, la manera en que organizan y consultan la información es diferente.

Para entenderlo, voy a tomar nuevamente como ejemplo las competencias asociadas a una iniciativa.

### Express y MongoDB

En la implementación con Express utilicé MongoDB como sistema de almacenamiento.

¿Qué es MongoDB?

Formalmente, MongoDB es una base de datos NoSQL orientada a documentos que almacena la información en estructuras similares a documentos JSON, internamente representados mediante BSON.

En palabras más sencillas, en lugar de organizar toda la información en tablas con filas y columnas, puedo almacenar documentos que contienen diferentes propiedades y estructuras.

Por ejemplo, una iniciativa tiene un arreglo con las referencias a las competencias relacionadas.

Para consultar la información completa de esas competencias utilizo una operación llamada `$lookup`, en `iniciativas.repository.js`:

```javascript
$lookup: {
  from: 'competencias',
  localField: 'competencias',
  foreignField: '_id',
  as: 'competenciasDetalle'
}
```

¿Qué hace `$lookup`?

Es una operación del pipeline de agregación de MongoDB que permite combinar información de diferentes colecciones.

En palabras más sencillas, es como decirle a MongoDB: «Tengo una iniciativa con referencias a varias competencias. Buscá esos documentos en la colección de competencias y devolveme su información».

De esta manera, obtengo los detalles de las competencias relacionadas con cada iniciativa sin tener que hacer manualmente cada búsqueda desde el código de Express.

### ASP.NET Core y SQL Server

En la implementación con .NET utilicé SQL Server, que es un sistema de gestión de bases de datos relacionales.

¿Qué es SQL Server?

Formalmente, Microsoft SQL Server es un sistema de administración de bases de datos relacionales que utiliza SQL para consultar y manipular información.

En palabras más sencillas, organiza los datos en tablas relacionadas entre sí mediante llaves primarias y foráneas.

A diferencia de MongoDB, aquí las relaciones están definidas dentro de la estructura de la base de datos.

Para consultar las relaciones desde mi código utilizo EF Core y sus métodos de navegación, como `Include`. Este fragmento sale de `Contrato.cs`:

```csharp
private IQueryable<Iniciativa> Iniciativas() => db.Iniciativas.Include(x => x.Propietario)
    .Include(x => x.Competencias).Include(x => x.Etiquetas).Include(x => x.Miembros).ThenInclude(x => x.Usuario)
    .Include(x => x.Proyecto).AsSplitQuery();
```

¿Qué está sucediendo aquí?

Estoy construyendo una consulta que parte de las iniciativas y pide incluir información relacionada:

- `Include(x => x.Propietario)`: incluye el propietario de la iniciativa.
- `Include(x => x.Competencias)`: incluye las competencias asociadas.
- `Include(x => x.Etiquetas)`: incluye sus etiquetas.
- `Include(x => x.Miembros)`: incluye los miembros del equipo.
- `ThenInclude(x => x.Usuario)`: permite continuar navegando desde los miembros hasta obtener la información de sus usuarios.
- `Include(x => x.Proyecto)`: incluye la información del proyecto relacionado.

Algo que vale la pena destacar es `AsSplitQuery()`.

¿Qué es AsSplitQuery?

Es una funcionalidad de EF Core que permite dividir la carga de las relaciones en varias consultas SQL, en lugar de intentar obtener toda la información mediante una única consulta con muchos JOIN.

En palabras más sencillas, imaginemos que una iniciativa tiene muchos miembros, etiquetas y competencias. Si intentara traer todas esas relaciones en una sola consulta con varios JOIN, terminaría multiplicando las filas del resultado.

`AsSplitQuery()` evita ese crecimiento innecesario al separar la carga de las colecciones en diferentes consultas.

Esto puede ayudar a mejorar el rendimiento cuando hay varias relaciones de tipo colección, aunque también implica ejecutar más de una consulta a la base de datos.

### Diferencias principales entre ambas implementaciones

Si comparo las dos tecnologías, puedo identificar diferencias importantes.

En MongoDB, las iniciativas guardan arreglos de referencias hacia los documentos de competencias. Esto permite almacenar y consultar esas referencias dentro del mismo documento, pero la base no revisa que esas referencias sean válidas: eso lo tenía que validar yo a mano en el servicio de Express.

En SQL Server, las relaciones se representan mediante llaves foráneas y tablas intermedias. Esto permite que la propia base de datos garantice la integridad referencial.

Por ejemplo, en mi proyecto, la relación entre iniciativas y competencias utiliza la tabla intermedia `IniciativaCompetencias`, con una llave primaria compuesta.

Otra diferencia está en la forma de consultar.

En Express utilizo `$lookup` para combinar documentos de diferentes colecciones, y tengo que escribir yo cada paso del pipeline. En .NET utilizo EF Core, que ya conoce las relaciones configuradas en el modelo y permite acceder a ellas mediante métodos como `Include` y `ThenInclude`.

Sin embargo, hay algo que ambas implementaciones tienen en común: las dos buscan entregar al frontend una estructura de información que pueda usar sin necesidad de conocer cómo está organizada internamente la base de datos.

Por eso, los DTOs también cumplen un papel importante en la implementación con .NET.

En definitiva, no significa que una tecnología sea necesariamente mejor que la otra. MongoDB trabaja con un enfoque orientado a documentos, mientras que SQL Server utiliza un modelo relacional. Cada una tiene características diferentes y ambas me permiten implementar las funcionalidades que necesita Innovation Hub.

Lo importante es comprender cómo cada tecnología resuelve las mismas necesidades y qué responsabilidades asume cada parte de mi aplicación.

### Qué gané y qué perdí

Con SQL Server gané que la base me cuida los datos: no puedo guardar una solicitud con una competencia que no existe, no se repite una competencia en la misma iniciativa y el índice filtrado evita dos solicitudes pendientes iguales. En Express todo eso dependía de que no se me olvidara validarlo en el servicio. También gané que EF Core arma las consultas con las relaciones a partir del modelo, sin tener que escribir el pipeline del `$lookup` paso por paso.

Lo que perdí fue flexibilidad. En MongoDB podía agregarle un campo nuevo a un documento y listo; ahora cualquier cambio en la estructura necesita una migración. Además, una iniciativa que en Mongo era un solo documento con sus arreglos, ahora está repartida en varias tablas (iniciativa, competencias, etiquetas, miembros), y para leerla completa hay que combinarlas.

Referencias: `iniciativas.repository.js`, `Contrato.cs`, `HubDb.cs` e `IniciativaDtos.cs`.
