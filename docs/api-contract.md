# Contrato de referencia · Avance 2

Referencia reconstruida a partir de Express y del cliente del commit `2d4edf6`, el estado de `main` anterior a la Tarea 3. El repositorio remoto consultado tiene `entrega-1` y `tarea-3`. La etiqueta `entrega-2` y su documento original están pendientes de localizar. El contenido de `cliente/` en la rama de revisión coincide con ese commit.

## Formato compartido

- Prefijo `/api`, cuerpos y respuestas JSON. Las sesiones usan `Authorization: Bearer <token>` con un token opaco. Las rutas públicas con sesión opcional rechazan un token inválido.
- Los identificadores públicos son 24 dígitos hexadecimales en texto. Un identificador inválido produce 400. Las fechas de instante se representan en UTC.
- Los listados paginados responden `{ items, page, size, total, totalPages }`. Admiten `page`, `size` y `sort` según el recurso, con página inicial 1, tamaño predeterminado 12 y máximo 100. Un prefijo `-` indica orden descendente.
- Los errores devuelven `{ error: { codigo, mensaje, detalles? } }`. Los casos evaluados incluyen 400 por validación, 401 por falta de sesión o credenciales inválidas, 403 por falta de permiso, 404 por recurso ausente o invisible, y 409 por conflicto de estado o unicidad.

## Rutas evaluadas y de apoyo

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

Fuentes en el repositorio: [montaje de Express](../servidor/src/app.js), [rutas de iniciativas](../servidor/src/iniciativas/inicitivas.routes.js), [rutas de solicitudes](../servidor/src/solicitudes/solicitudes.routes.js) y [cliente HTTP de React](../cliente/src/api/cliente.js).
