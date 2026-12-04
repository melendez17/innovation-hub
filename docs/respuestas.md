# Respuestas de la entrega final · Innovation Hub

## 1. Arquitectura de una petición

En el CRUD de Solicitudes, React envía `POST /api/iniciativas/{id}/solicitudes` con el token Bearer y el cuerpo del formulario. ASP.NET Core toma el identificador de la ruta y ejecuta el controlador. Este recibe su servicio por constructor y se encarga de traducir el resultado a una respuesta HTTP. [IniciativasController.cs](../servidor-net/Controllers/IniciativasController.cs) · [RespuestaHttp.cs](../servidor-net/Controllers/RespuestaHttp.cs)

```csharp
[HttpPost("api/iniciativas/{id}/solicitudes")]
public Task<IResult> CrearSolicitud(string id) => servicio.CrearSolicitud(id).AHttp();
```

En el servicio, `Autenticar` obtiene la identidad a partir de la sesión. El servicio comprueba que la iniciativa sea visible, que acepte solicitudes y que el solicitante no sea el dueño ni integre ya su equipo. Tras validar el JSON, convierte la entrada al record `CrearSolicitudDto` y resuelve la competencia mediante EF. El contexto expone el conjunto de solicitudes y configura sus llaves foráneas con la iniciativa, el usuario y la competencia. [Solicitudes.cs](../servidor-net/Servicios/Solicitudes.cs) · [HubDb.cs](../servidor-net/Datos/HubDb.cs)

```csharp
var s = new Solicitud { Iniciativa = i, Solicitante = u };
var datos = ValidarSolicitud(await Cuerpo());
var entrada = new CrearSolicitudDto(datos.Competencia, datos.Mensaje, datos.Rol, datos.Disponibilidad);
await AplicarSolicitud(s, entrada.CompetenciaId, entrada.Mensaje, entrada.Rol, entrada.Disponibilidad);
db.Solicitudes.Add(s);
try { await db.SaveChangesAsync(); }
```

EF Core inserta la fila en SQL Server y el índice filtrado evita que el mismo usuario tenga dos solicitudes pendientes para la misma iniciativa. Si el guardado y la confirmación de la transacción salen bien, el servicio arma la respuesta. El adaptador HTTP serializa ese DTO y devuelve 201. Un conflicto por duplicidad termina en 409 con el formato de error de la API. [SolicitudDtos.cs](../servidor-net/Dtos/SolicitudDtos.cs) · [Program.cs](../servidor-net/Program.cs)

```csharp
await tx.CommitAsync();
return Resultado.Json(new SolicitudCreadaDto(s.PublicId, i.PublicId, u.PublicId,
    s.Mensaje, s.Competencia.PublicId, s.Rol, s.Disponibilidad, s.FechaSolicitud, s.Estado), statusCode: 201);
```

## 2. Entity Framework Core

La migración registra una fila por pareja iniciativa–competencia. La llave primaria compuesta evita repetir el vínculo. Cada columna apunta a su tabla de origen. Si se elimina una iniciativa, sus vínculos pueden irse en cascada. Una competencia referenciada queda protegida por su propia llave foránea. [Migración Inicial](../servidor-net/Migrations/20261130145124_Inicial.cs)

```csharp
table.PrimaryKey("PK_IniciativaCompetencias", x => new { x.CompetenciaId, x.IniciativaId });
table.ForeignKey(
    name: "FK_IniciativaCompetencias_Competencias_CompetenciaId",
    column: x => x.CompetenciaId,
    principalTable: "Competencias",
    principalColumn: "Id");
```

La entidad intermedia tiene ambas claves y navegaciones. El contexto configura la relación con `UsingEntity<IniciativaCompetencia>`. Así podemos filtrar una iniciativa por sus competencias mediante la navegación `Competencias`. [Modelo.cs](../servidor-net/Modelos/Modelo.cs) · [HubDb.cs](../servidor-net/Datos/HubDb.cs)

```csharp
model.Entity<Iniciativa>().HasMany(x => x.Competencias).WithMany().UsingEntity<IniciativaCompetencia>(
    right => right.HasOne(x => x.Competencia).WithMany().HasForeignKey(x => x.CompetenciaId).OnDelete(DeleteBehavior.NoAction),
    left => left.HasOne(x => x.Iniciativa).WithMany().HasForeignKey(x => x.IniciativaId).OnDelete(DeleteBehavior.Cascade),
    join => join.HasKey(x => new { x.CompetenciaId, x.IniciativaId }));
```

En la consulta de catálogo, `Any` por identificador público se traduce a un predicado de existencia. En SQL el filtro tiene la forma `EXISTS (SELECT 1 FROM IniciativaCompetencias … JOIN Competencias … WHERE IniciativaId = … AND PublicId = @id)`. Al construir el filtro todavía no se ejecuta SQL. `CountAsync` ejecuta el conteo y `ToListAsync` materializa la página. El orden y la paginación se aplican antes de materializar. [Iniciativas.cs](../servidor-net/Servicios/Iniciativas.cs)

```csharp
if (Filtro("competenciaId") is { } competencia)
{
    var id = ValidarId(competencia);
    q = q.Where(i => i.Competencias.Any(c => c.PublicId == id));
}
```

En la edición se carga la iniciativa existente con seguimiento, se cambian sus propiedades y su colección de competencias y se llama a `SaveChangesAsync`. EF compara lo cargado con el estado actual. Actualiza las columnas que cambiaron y agrega o elimina las filas intermedias según corresponda. [Iniciativas.cs](../servidor-net/Servicios/Iniciativas.cs)

```csharp
i.Competencias = await Competencias(datos.Competencias);
i.Titulo = datos.Titulo;
i.Tipo = datos.Tipo;
i.Resumen = datos.Resumen;
i.Descripcion = datos.Descripcion;
```

## 3. DTOs y entidades

La entidad Solicitud contiene el identificador interno heredado, las llaves numéricas y las navegaciones que EF necesita para persistir y consultar. El tipo de entrada que usa el servicio al crear la solicitud contiene cuatro datos del formulario. La iniciativa viene de la ruta, el solicitante viene de la sesión y el estado inicial y la fecha los asigna el servidor. El DTO de salida de creación devuelve identificadores públicos en texto y los campos que Express responde al crear. [Modelo.cs](../servidor-net/Modelos/Modelo.cs) · [SolicitudDtos.cs](../servidor-net/Dtos/SolicitudDtos.cs)

```csharp
class Solicitud : Entidad
{
    public int IniciativaId { get; set; }
    public Iniciativa Iniciativa { get; set; } = null!;
    public int SolicitanteId { get; set; }
    public Usuario Solicitante { get; set; } = null!;
    public int CompetenciaId { get; set; }
    public Competencia Competencia { get; set; } = null!;
```

```csharp
internal sealed record CrearSolicitudDto(string CompetenciaId, string Mensaje, string Rol, string Disponibilidad);
```

```csharp
internal sealed record SolicitudCreadaDto(
    string _id, string IniciativaId, string SolicitanteId, string Mensaje, string CompetenciaId,
    string Rol, string Disponibilidad, DateTimeOffset FechaSolicitud, string Estado);
```

El método de creación convierte el resultado al DTO después de confirmar la transacción. En la consulta de detalle el contrato pide más información y se utiliza el record `SolicitudDto`. Exponer la entidad incluiría detalles internos que React no usa. Además, al serializar la navegación hacia Usuario podría salir información privada, como el hash de contraseña. [Solicitudes.cs](../servidor-net/Servicios/Solicitudes.cs)

## 4. Records

```csharp
internal sealed record CrearSolicitudDto(string CompetenciaId, string Mensaje, string Rol, string Disponibilidad);
internal sealed record ActualizarSolicitudDto(string CompetenciaId, string Mensaje, string Rol, string Disponibilidad);
```

Estos records representan dos operaciones distintas del contrato aunque hoy compartan campos. El compilador genera el constructor posicional, propiedades con `init`, una operación de deconstrucción, igualdad por valor y sus métodos relacionados, además de soporte para copiar con `with`. El programa puede fijar cada propiedad al construir el DTO y leerla después. En estos records los campos son cadenas inmutables. Para un record que contenga un arreglo, la referencia tendría `init` pero los elementos seguirían siendo mutables. [SolicitudDtos.cs](../servidor-net/Dtos/SolicitudDtos.cs)

Las entidades se mantienen como clases con propiedades modificables porque una edición cambia el estado de la entidad rastreada. En una solicitud ya cargada, EF conserva la identidad de esa fila y detecta los cambios sobre el objeto cuando se guarda. La igualdad por valor de un record es útil para comparar mensajes de entrada y salida. La identidad de una entidad persistida depende de su clave. En el listado de solicitudes, el servicio también usa una expresión de proyección para que EF obtenga los datos del DTO sin materializar cada entidad completa. [Modelo.cs](../servidor-net/Modelos/Modelo.cs) · [Solicitudes.cs](../servidor-net/Servicios/Solicitudes.cs)

## 5. Express y MongoDB frente a ASP.NET Core y SQL Server

Ambos servidores pueden consultar una iniciativa con sus competencias. En Express se armó un `$lookup` en el repositorio de MongoDB. Cada iniciativa guarda un arreglo con las referencias a documentos de la colección `competencias`. [Repositorio de iniciativas de Express](../servidor/src/iniciativas/iniciativas.repository.js)

```javascript
$lookup: {
  from: 'competencias', // Asegúrate de que este sea el nombre exacto de la colección de competencias
  localField: 'competencias',
  foreignField: '_id',
  as: 'competenciasDetalle'
}
```

Con EF Core, la consulta indica las relaciones que necesita a través de `Include`. El contexto ya conoce las llaves y cómo llegar a la tabla intermedia. `AsSplitQuery` permite cargar las colecciones en consultas separadas, evitando multiplicar en un único resultado todas las combinaciones de etiquetas, miembros y competencias. El servicio convierte el resultado a la forma pública de la API. [Contrato.cs](../servidor-net/Servicios/Contrato.cs)

```csharp
private IQueryable<Iniciativa> Iniciativas() => db.Iniciativas.Include(x => x.Propietario)
    .Include(x => x.Competencias).Include(x => x.Etiquetas).Include(x => x.Miembros).ThenInclude(x => x.Usuario)
    .Include(x => x.Proyecto).AsSplitQuery();
```

MongoDB permite leer y cambiar el arreglo de referencias como parte del documento de la iniciativa. Mantener referencias válidas a otros documentos exige validación en el servicio. SQL Server garantiza las referencias con llaves foráneas y la unicidad de cada pareja con la llave compuesta. Consultar la relación exige combinar tablas. EF Core genera las operaciones SQL a partir del modelo y mantiene el contrato público en texto mediante DTOs. [HubDb.cs](../servidor-net/Datos/HubDb.cs) · [IniciativaDtos.cs](../servidor-net/Dtos/IniciativaDtos.cs)
