# Contrato de la API · Avance 2

Este es el contrato que usa el cliente React desde el Avance 2 (etiqueta `entrega-2`, commit `2d4edf6`). Lo armé a partir de las rutas del servidor Express y de las llamadas que hace React en `cliente/src/api/cliente.js`. El servidor .NET de la entrega final tiene que respetarlo tal cual: mismas rutas, mismos verbos, mismo JSON y mismos códigos de estado. Por eso el cliente no se tocó.

Aquí solo están las rutas de lo que migramos a .NET (sesión, iniciativas y solicitudes) y los GET que necesitan esas pantallas.

## Reglas generales

- Todas las rutas empiezan con `/api` y trabajan con JSON.
- Para las rutas con sesión se manda `Authorization: Bearer <token>`. En las rutas públicas el token es opcional, pero si se manda uno inválido se responde 401.
- Los ids son textos de 24 caracteres hexadecimales (como los ObjectId de Mongo). Si el id no tiene ese formato se responde 400.
- Las fechas van en UTC.
- Los listados vienen paginados así: `{ items, page, size, total, totalPages }`. Se puede mandar `page`, `size` y `sort`. Por defecto la página es 1 y el tamaño 12, con un máximo de 100. Si `sort` empieza con `-` el orden es descendente.
- Los errores siempre tienen la forma `{ error: { codigo, mensaje, detalles? } }`:
  - 400 si los datos no son válidos
  - 401 si no hay sesión o las credenciales están mal
  - 403 si hay sesión pero no hay permiso
  - 404 si el recurso no existe o el usuario no lo puede ver
  - 409 si hay un conflicto, por ejemplo una solicitud pendiente repetida

## Rutas

| Método y ruta relativa | Entrada y comportamiento | Éxito |
| --- | --- | --- |
| POST `/usuarios` | Nombre, apellidos, carrera, tipo, correo, contraseña, confirmación y aceptación de términos. | 201, datos de la cuenta sin contraseña. |
| POST `/sesiones` | `email`, `password`. | 200, `token`, `expiresAt`, `usuario`. |
| GET / DELETE `/sesiones/actual` | Token válido. | 200 con `expiresAt` y `usuario`, o 204 al cerrar. |
| GET `/usuarios/me` | Identidad obtenida de la sesión. | 200, perfil y competencias. |
| GET `/competencias` | Catálogo público. | 200, arreglo de `{ _id, nombre }`. |
| GET `/iniciativas` | Filtros de ámbito, tipo, categoría, competencia, estado, propietario, visibilidad, cupo o texto. | 200, listado paginado. |
| GET `/iniciativas/{id}` | Visibilidad y rol determinan el acceso. Una restringida puede devolver solo resumen y `accesoCompleto: false`. | 200, detalle o vista restringida. |
| POST `/iniciativas` y PUT `/iniciativas/{id}` | `titulo`, `tipo`, `resumen`, `descripcion`, `problema`, `beneficiados`, `categoria`, `visibilidad`, `competencias`, `cantidadIntegrantes` y `etiquetas`. | 201 al crear borrador o 200 al editar. |
| POST `/iniciativas/{id}/publicacion` | El propietario publica un borrador. | 200, iniciativa publicada. |
| DELETE `/iniciativas/{id}` | Propietario. Se archiva si existen relaciones que mantener. | 200 con iniciativa archivada o 204 si se eliminó. |
| GET `/iniciativas/{id}/miembros` | Visibilidad de la iniciativa y permisos del equipo. | 200, integrantes con su rol y fecha. |
| POST `/iniciativas/{id}/solicitudes` | `competenciaId`, `mensaje`, `rol`, `disponibilidad`. Solicitante extraído de la sesión. | 201, solicitud pendiente. |
| GET `/solicitudes` y GET `/iniciativas/{id}/solicitudes` | Solicitudes propias o recibidas por el dueño. Filtros de estado, competencia, rol y fechas. Las propias permiten filtrar por iniciativa. | 200, listado paginado. |
| GET `/solicitudes/{id}` | Solicitante o dueño de la iniciativa. | 200, solicitud detallada. |
| PUT `/solicitudes/{id}` | El solicitante edita los cuatro campos de una solicitud pendiente. | 200, solicitud actualizada. |
| POST `/solicitudes/{id}/cancelacion` | El solicitante cancela una solicitud pendiente. | 200, estado `Cancelada`. |
| POST `/solicitudes/{id}/resolucion` | Dueño de la iniciativa. `decision` debe ser `Aceptada` o `Rechazada`, con `comentario` opcional. | 200, estado y respuesta. Si acepta, incorpora al equipo. |

Para revisar de dónde sale cada ruta: [montaje de Express](../servidor/src/app.js), [rutas de iniciativas](../servidor/src/iniciativas/inicitivas.routes.js), [rutas de solicitudes](../servidor/src/solicitudes/solicitudes.routes.js) y [cliente HTTP de React](../cliente/src/api/cliente.js).
