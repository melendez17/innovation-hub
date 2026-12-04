# Guía de entrega final · Innovation Hub

Fuente: *SOFT-12 · Consigna de entrega final del proyecto, versión ajustada*, Universidad CENFOTEC, pp. 1–11.

- **Fecha:** miércoles 9 de diciembre de 2026, 11:55 p. m.
- **Entrega:** subir a Moodle un archivo TXT con el enlace al repositorio de GitHub. La etiqueta `entrega-3` debe apuntar al commit entregado.
- **Presentación:** en la semana 14, demostrar registro, inicio de sesión y los dos CRUD desde el cliente React del Avance 2.
- **Peso:** 20 % del curso. Dentro de esta entrega, el producto aporta 80 % (criterios 1–8) y el documento de respuestas 20 % (criterios 9–13).

## Alcance de Innovation Hub

| Parte | Selección para este proyecto | Qué debe poder demostrarse |
| --- | --- | --- |
| Autenticación | Registro e inicio de sesión | Registrar con contraseña protegida mediante hash, iniciar y cerrar sesión, enviar el mismo tipo de token que espera React y obtener 401 con un token ausente o inválido en una ruta protegida. |
| Categoría A | **Iniciativas** | Crear, listar, consultar, editar y eliminar o archivar. Incluir propietario, competencias y visibilidad. Probar la publicación y que un usuario autenticado sin permiso recibe 403 al editar o eliminar. |
| Categoría B | **Solicitudes de participación** | Crear, listar propias y recibidas, consultar, editar, cancelar y resolver según el rol y el estado. La cancelación es la baja prevista por el dominio. |
| Consultas de apoyo | Competencias, perfil y detalle de iniciativa según las pantallas | Mantener los GET que necesitan los formularios y listados de React. Para aceptar una solicitud, conservar la incorporación al equipo como parte de la operación del dominio. |

El cliente de referencia es el de `entrega-2`. En la demostración debe usar el servidor de `entrega-3` cambiando `VITE_API_URL`. Hay que comparar rutas, verbos, parámetros, campos JSON, códigos HTTP y formato de errores. Si es inevitable un cambio en React, el README debe explicar cuál fue y por qué.

La consigna acotada usa datos de prueba que permitan demostrar el sistema desde una base vacía. OpenAPI, CI, servicios externos desde .NET y la migración del resto del dominio quedan fuera del alcance evaluado. GitHub se consulta desde React, como en el Avance 2.

## Ajustes y comprobaciones antes de etiquetar

| Requisito | Estado de la rama `entrega-final-dotnet` |
| --- | --- |
| SQL Server y datos de prueba | La migración crea 12 tablas y GitHub Actions ya validó el esquema y la carga de demostración. Durante el ajuste, comprobar que entidades, navegaciones y `DbSet` correspondan a cada tabla, incluidas las intermedias. |
| Controladores y capas | La API registra rutas en `Program.cs` y las delega a `Contrato`. Falta reorganizar el código en `Controllers/`, `Servicios/`, `Dtos/`, `Modelos/` y `Datos/`. Los controladores deben recibir el servicio por constructor y traducir sus resultados a HTTP. |
| DTOs y EF Core | Hay validaciones, consultas asíncronas y paginación en SQL. Falta declarar como `record` los DTOs de creación, actualización y salida, proyectar con `Select` donde corresponda y comprobar la equivalencia de los errores. |
| Autenticación y secretos | La API emite tokens Bearer opacos y guarda su hash. Revisar cómo aplicar la clave de token en User Secrets conservando el formato de token del contrato. Comprobar 401, visibilidad y 403 en los dos CRUD. |
| Contrato de referencia | Express está en `servidor/`. En GitHub no se encontró la etiqueta `entrega-2` ni, en la historia disponible, el archivo `docs/api-contract.md`. Recuperar el original del Avance 2 o identificar el commit de referencia antes de afirmar paridad exacta. Conservar ambos servidores. La consigna muestra `servidor-js/` como nombre para Express. |
| Demostración desde React | La ejecución de CI comprobó catálogo, detalle, inicio de sesión y perfil en navegador, y el flujo principal por HTTP sobre SQL Server. Falta completar los dos CRUD y registro en el navegador con el cliente de referencia. |
| Documento de respuestas | Falta crear `docs/respuestas.md` con los extractos reales del código reorganizado. |
| Publicación | Publicar `entrega-3` cuando se hayan verificado el código y los documentos que van a entregarse. El historial debe evidenciar el avance progresivo del trabajo. |

## Contenido de `docs/respuestas.md`

Usar código del commit de entrega, indicar su archivo y explicar el fragmento con palabras propias. La extensión sugerida es de media a una página por respuesta.

1. **Arquitectura.** Seguir una petición real desde el controlador hasta el servicio, el contexto o entidad y el DTO. Explicar el orden y la responsabilidad de cada pieza.
2. **EF Core.** Mostrar una relación en la migración, las entidades y la configuración del contexto. Explicar qué SQL produce una consulta, cuándo se ejecuta y cómo detecta y guarda los cambios al llamar a `SaveChangesAsync`.
3. **DTOs.** Comparar la entidad con los DTOs de entrada y salida de una misma ruta. Explicar la conversión y qué datos o relaciones se expondrían si se devolviera la entidad.
4. **Records.** Mostrar dos records reales y explicar la igualdad por valor, la inmutabilidad de las propiedades posicionales, lo que genera el compilador y por qué las entidades rastreadas son clases.
5. **Comparación.** Mostrar la misma operación en Express y .NET. Explicar cómo cambia la implementación y cómo se representa una relación concreta en MongoDB y SQL Server, con sus ventajas y costos.

## Secuencia para cerrar la entrega

1. Recuperar la referencia de Avance 2 y fijar el contrato de autenticación, iniciativas, solicitudes y los GET de apoyo.
2. Ajustar la arquitectura de .NET, los DTOs, las validaciones y la configuración de secretos.
3. Recrear SQL Server desde cero y ejecutar las comprobaciones del contrato y de permisos.
4. Recorrer los dos CRUD desde React y escribir las cinco respuestas usando el código comprobado.
5. Revisar README, commitear la entrega, publicar `entrega-3` y entregar el TXT en Moodle.
