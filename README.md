# Innovation Hub

Proyecto del curso SOFT-12 — Programación Web Avanzada, Universidad CENFOTEC.

**Estudiante:** Andrés Meléndez
**Sección:** SCV2    **Periodo:** III cuatrimestre 2026
**Docente:** Álvaro Cordero Peña

## Descripción

Innovation Hub es una aplicación web para que la comunidad universitaria publique ideas, necesidades y retos, indique qué competencias necesita cada iniciativa y arme equipos interdisciplinarios con las personas que se postulan.

## Estructura del repositorio

```
innovation-hub/
├── README.md
├── docs/
│   ├── api-contract.md     contrato de la API (Avance 2)
│   ├── modelo-datos.md     modelo relacional y plan de migración
│   └── respuestas.md       respuestas de la entrega final
├── avance1/                prototipo en HTML, Sass, Bootstrap y JavaScript
├── cliente/                cliente React (Avance 2, sin cambios)
├── servidor/               servidor Express + MongoDB (Avance 2, se conserva)
├── servidor-net/           servidor ASP.NET Core + EF Core + SQL Server (entrega final)
│   ├── Program.cs
│   ├── Controllers/
│   ├── Modelos/
│   ├── Datos/
│   ├── Dtos/
│   ├── Servicios/
│   └── Migrations/         la base se crea con migraciones de EF
└── herramientas/           script para la tabla de commits
```

## Entrega final: qué se migró a .NET

En esta entrega pasé parte del servidor de Express a ASP.NET Core con Entity Framework Core y SQL Server. El cliente React es el mismo del Avance 2 y solo cambia la variable `VITE_API_URL` para que apunte al servidor nuevo.

Lo que se migró:

- **Registro e inicio de sesión.** La contraseña se guarda con hash, el inicio de sesión devuelve el token que React ya usaba y las rutas protegidas responden 401 si no se envía un token válido.
- **CRUD de la categoría A: Iniciativas.** Crear, listar, consultar, editar, publicar y eliminar o archivar, con su propietario, sus competencias y su visibilidad.
- **CRUD de la categoría B: Solicitudes de participación.** Crear una solicitud a una iniciativa, listar las propias y las recibidas, consultar, editar mientras esté pendiente, cancelar y aceptar o rechazar. Cuando se acepta, la persona entra al equipo de la iniciativa.
- **Consultas de apoyo** que usan esas pantallas: competencias, perfil de usuario y detalle de la iniciativa.

El resto del sistema queda para el reto final.

**Autorización:** apliqué el nivel completo. Solo el propietario puede editar, publicar o eliminar una iniciativa y ver las solicitudes que recibe; solo quien hizo una solicitud puede editarla o cancelarla. Si la persona tiene sesión pero no tiene permiso, el servidor responde 403. Las iniciativas privadas o restringidas solo se muestran completas a quien le corresponde.

**Cambios al cliente:** ninguno. La carpeta `cliente/` es la misma del Avance 2; para usarla con .NET solo se cambia `VITE_API_URL`.

## Cómo ejecutar el proyecto

### Lo que se necesita

- [SDK de .NET 10](https://dotnet.microsoft.com/download)
- SQL Server (SQL Server Express o un contenedor de SQL Server 2022)
- Node.js 22 o superior para el cliente

Si usas Docker, esto levanta un SQL Server local. Antes define `MSSQL_SA_PASSWORD` en la terminal con una contraseña fuerte:

```bash
docker run --detach --name innovation-sql --publish 127.0.0.1:1433:1433 \
  --env ACCEPT_EULA=Y --env MSSQL_PID=Developer --env MSSQL_SA_PASSWORD \
  --volume innovation-sql-data:/var/opt/mssql \
  mcr.microsoft.com/mssql/server:2022-latest
```

### 1. Configurar los secretos con User Secrets

La cadena de conexión y la clave del token no están en el repositorio. Se guardan con User Secrets desde `servidor-net/`:

```bash
cd servidor-net
dotnet user-secrets set "ConnectionStrings:InnovationHub" "Server=localhost,1433;Database=InnovationHub;User Id=sa;Password=TU_CONTRASEÑA;TrustServerCertificate=True"
dotnet user-secrets set "Sesion:Clave" "$(openssl rand -hex 32)"
```

Con SQL Server Express en Windows y autenticación de Windows, la cadena sería parecida a `Server=localhost\SQLEXPRESS;Database=InnovationHub;Trusted_Connection=True;TrustServerCertificate=True`.

Si se cambia `Sesion:Clave`, los tokens que ya existían dejan de funcionar y hay que volver a iniciar sesión.

### 2. Crear la base de datos

La base se crea desde cero con las migraciones de EF Core y después se cargan los datos de prueba:

```bash
dotnet tool restore
dotnet ef database update
dotnet run -- --seed-demo
```

### 3. Ejecutar el servidor

```bash
dotnet run -- --urls http://localhost:3000
```

La API queda en `http://localhost:3000/api`. Si el cliente corre en otro origen distinto de `http://localhost:5173`, se puede cambiar con la configuración `ClientOrigin` para CORS.

### 4. Ejecutar el cliente

En otra terminal:

```bash
cd cliente
cp .env.example .env.local
npm ci
npm run dev
```

`.env.example` ya trae `VITE_API_URL=http://localhost:3000/api`.

### 5. Probar

Se puede crear una cuenta nueva o usar los usuarios de prueba `ana@demo.innovation.test` o `diego@demo.innovation.test`, los dos con la contraseña `Demo2026!`.

## Servidor Express (Avance 2)

El servidor de Express con MongoDB sigue en `servidor/`. Lo dejé para poder comparar las dos implementaciones en la pregunta 5 de [las respuestas](docs/respuestas.md).

## Documentación

- [Contrato de la API](docs/api-contract.md)
- [Modelo relacional y plan de migración](docs/modelo-datos.md)
- [Respuestas de la entrega final](docs/respuestas.md)
- [Consultas SQL](docs/consultas.sql)
- [Diseño de las rutas](docs/rutas.md)
- [Investigación sobre Entity Framework Core](docs/investigacion-efcore.md)

## Avance 1

Para ver el prototipo basta con abrir `avance1/index.html` en el navegador. Recomiendo usar una ventana de incógnito para que no interfiera lo guardado en Local Storage.

Decisiones de diseño:

- Usé una paleta de azules para toda la página.
- Diseñé primero para móvil (mobile first) para que fuera responsiva.
- Agregué íconos de FontAwesome para darle más personalidad.

## Resumen de commits

<!-- INICIO TABLA COMMITS -->
| # | Fecha | Hash | Mensaje |
|---|-------|------|---------|
| 1 | 2026-11-04 | 1225235 | Creación de proyecto con vite |
| 2 | 2026-11-04 | 338a4bd | Generación de tarjetas de iniciativa |
| 3 | 2026-11-05 | 36ca4b8 | Componente de Encabezado |
| 4 | 2026-11-06 | 34bf48d | Componentes de Barra de Busqueda y Filtro |
| 5 | 2026-11-07 | 2441d5a | Funcionalidad de mostrar tarjetas de iniciativa dependiendo de su nivel de visibilidad |
| 6 | 2026-11-07 | d618188 | Crear proyecto servidor para manejar el Backend |
| 7 | 2026-11-07 | b761144 | Crear Rrepository, Service, Controlle y Routes para colección Iniciativas con funcionalidad GET[ |
| 8 | 2026-11-07 | 31593cd | Crear Repository, Service, Controller y Rutes para la colección usuarios con funcionalidad GET |
| 9 | 2026-11-07 | 25689ad | POST de coleccion Iniciativas |
| 10 | 2026-11-08 | b08e02c | Correcciones para completar la funcionalidad POST de iniciativas |
| 11 | 2026-11-08 | 9f0aca1 | Crear validacion de campos para Usuarios y agregar la funcionalidad POST |
| 12 | 2026-11-08 | 27167b3 | PATCH para agragar miembros y DELETE en iniciativas |
| 13 | 2026-11-08 | 22e0bfa | Crear IniciatiaApi y cargar las tarjetas de iniciativa desde la base de datos |
| 14 | 2026-11-08 | 1caa500 | Incorporar ReactRouter para navegar las diferentes paginas |
| 15 | 2026-11-08 | c88e23a | Cargar detalles de Iniciativa en la pagina de detalles |
| 16 | 2026-11-09 | deb19fb | Guardé contraseñas mediante hash y excluí credenciales de las respuestas |
| 17 | 2026-11-09 | 68eb063 | Ya probé los archivos de prueba y voy a retirarlos |
| 18 | 2026-11-09 | 768864a | Agregué y validé el inicio y cierre de sesión |
| 19 | 2026-11-09 | 73332d1 | Añadí que se asigne el propietario de alguna iniciativa directamente desde la sesión |
| 20 | 2026-11-09 | 16769f9 | Función para que solo el propietario pueda eliminar una iniciativa |
| 21 | 2026-11-09 | f859826 | Función para que archivemos las iniciativas si tienen información relacionada |
| 22 | 2026-11-09 | 88f255b | Ajustes de visibilidad de iniciativas según el rol del usuario |
| 23 | 2026-11-09 | 5d6fe50 | Deshabilité la ruta para agregar miembros directamente |
| 24 | 2026-11-09 | 315470a | Agregué que el propietario pueda editar una iniciativa |
| 25 | 2026-11-09 | d7ecebf | Endpoint para publicar iniciativas |
| 26 | 2026-11-09 | fa704ae | Consulta de perfil del usuario |
| 27 | 2026-11-09 | 9ef199d | Edición de perfil del usuario |
| 28 | 2026-11-09 | 44520cd | Catálogo de competencias |
| 29 | 2026-11-09 | 1bee084 | Registro de solicitudes de participación |
| 30 | 2026-11-09 | b2d56da | Consulta de solicitudes de participación |
| 31 | 2026-11-09 | de4d756 | Funcionalidad para que se puedan editar las solicitudes que están en estado pendiente |
| 32 | 2026-11-09 | cbfff7c | Cancelación de solicitudes pendientes |
| 33 | 2026-11-09 | 2faedad | Función para aceptar y rechazar solicitudes de participación |
| 34 | 2026-11-09 | dc8ceca | Consulta de equipos de las iniciativas |
| 35 | 2026-11-09 | 0f9efb2 | Retiro de integrantes de las iniciativas |
| 36 | 2026-11-09 | 1be3202 | Filtros y paginación de solicitudes |
| 37 | 2026-11-09 | 8beb74d | Búsqueda y paginación de iniciativas |
| 38 | 2026-11-09 | 87e7f70 | Búsqueda de usuarios y consulta de perfiles |
| 39 | 2026-11-09 | b42b548 | Conversión y consulta de proyectos |
| 40 | 2026-11-09 | 9257c9f | Conecté las pantallas de React y completé la experiencia de usuario |
| 41 | 2026-11-09 | 32d3105 | agregando datos de demostración |
| 42 | 2026-11-08 | 2d4edf6 | README arreglado |
| 43 | 2026-11-24 | da2dd80 | Documentar el diseño relacional de la Tarea 3, parte B |
| 44 | 2026-11-24 | e57cc5f | Agregar diagrama UML con los atributos del modelo relacional |
| 45 | 2026-11-30 | b6cdb6f | Integrar la documentación de la Tarea 3, parte B |
| 46 | 2026-11-30 | ec667ec | Implementar la API de Innovation Hub con .NET 10 y EF Core |
| 47 | 2026-11-30 | 877cca0 | Validar la API y sus migraciones con SQL Server en CI |
| 48 | 2026-11-30 | f9dd61e | Probar el cliente React contra la API y SQL Server |
| 49 | 2026-12-04 | f86872a | Documentar el alcance de la consigna ajustada de entrega final |
| 50 | 2026-12-04 | d423ff1 | Alinear API, DTOs y pruebas con la consigna de entrega final |
| 51 | 2026-12-04 | b5d9390 | Completar respuestas y cotejar formatos del CRUD de solicitudes |
| 52 | 2026-12-04 | b81d7fd | Proyectar solicitudes en SQL y tipar respuestas de perfil |
<!-- FIN TABLA COMMITS -->

Para que la tabla se actualice sola antes de cada commit:

```bash
cp herramientas/tabla-commit.sh .git/hooks/pre-commit
```
