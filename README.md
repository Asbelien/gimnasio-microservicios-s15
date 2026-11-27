# Gimnasio: microservicios con API Gateway y Ocelot (Semana 15)

Un **API Gateway** con Ocelot es el único punto de entrada a dos microservicios de un gimnasio. El cliente solo conoce la dirección del gateway.

| Proyecto | Qué hace | Puerto local |
|---|---|---|
| `GatewayApi` | API Gateway con Ocelot 25: recibe todas las peticiones, valida el JWT en las rutas protegidas y las reenvía al servicio que corresponde | 5000 |
| `Gimnasio.Api` (microservicio 1) | La API en capas de la Semana 14, sin cambios en su lógica: registro e inicio de sesión (emite el JWT), socios y membresías con permisos por rol, base SQL Server | 5278 |
| `Entrenadores.Api` (microservicio 2) | Staff de entrenadores del gimnasio (especialidad y turno), con datos en memoria. Valida el mismo JWT y exige autenticación en todos sus endpoints | 5056 |

Cada servicio corre en su propio puerto y no comparte base de datos ni clases con el otro. `Gimnasio.Api` sigue formada por `Gimnasio.Entidades`, `Gimnasio.Datos` y `Gimnasio.Negocio`.

```
              Cliente (Postman, archivo .http, navegador)
                              |
                              v
                   GatewayApi :5000  /gateway/...
                   valida el JWT en las rutas con token
                    |                              |
                    v                              v
     Gimnasio.Api :5278  /api/...         Entrenadores.Api :5056  /api/entrenadores
     login, socios, membresías            staff en memoria
     SQL Server (GimnasioDB)              valida el JWT
```

## Tabla de rutas (`GatewayApi/ocelot.json`)

| Upstream (cliente → gateway) | Método | Downstream (gateway → servicio) | Token en el gateway |
|---|---|---|---|
| `/gateway/auth/{everything}` | POST | `localhost:5278` `/api/auth/{everything}` | No |
| `/gateway/auth/perfil` | GET | `localhost:5278` `/api/auth/perfil` | Sí |
| `/gateway/socios{everything}` | GET | `localhost:5278` `/api/socios{everything}` | No |
| `/gateway/socios{everything}` | POST, PUT, DELETE | `localhost:5278` `/api/socios{everything}` | Sí |
| `/gateway/membresias{everything}` | GET | `localhost:5278` `/api/membresias{everything}` | No |
| `/gateway/membresias{everything}` | POST, PUT, DELETE | `localhost:5278` `/api/membresias{everything}` | Sí |
| `/gateway/entrenadores{everything}` | GET | `localhost:5056` `/api/entrenadores{everything}` | Sí |

- El prefijo `/gateway` se cambia por `/api` y el comodín `{everything}` copia el resto de la ruta (`/1`, `/1/membresias`, `?vigente=true`), así no se repite una ruta por cada endpoint.
- "Token en el gateway = Sí" significa que Ocelot valida el JWT (`AuthenticationOptions` con el esquema `Bearer`) antes de reenviar. Si falta o no es válido, responde 401 y la petición no llega al servicio.
- Los GET de `Gimnasio.Api` son públicos en el gateway, pero la API los sigue protegiendo con `[Authorize]` (no se cambió su lógica). El **rol** lo sigue exigiendo la API: un token válido de Entrenador pasa el gateway y la API responde 403 en las escrituras.
- En la nube el gateway carga `ocelot.Production.json`: las mismas rutas, con el host público de cada servicio.
- `GET /` y `GET /gateway` muestran una página de inicio (JSON) con las rutas del gateway, leídas del mismo archivo de rutas, sin exponer las direcciones internas (`GatewayApi/Inicio/PaginaDeInicio.cs`).

## Microservicio 2: Entrenadores.Api

| Método | Ruta | Códigos |
|---|---|---|
| GET | `api/entrenadores` | 200, 401 |
| GET | `api/entrenadores/{id}` | 200, 401, 404 |

Cuatro entrenadores en memoria con nombre, especialidad y turno. Valida el token con la misma clave, emisor (`GimnasioApi`) y audiencia (`GimnasioClientes`) que `Gimnasio.Api` y no emite tokens.

## Microservicio 1: Gimnasio.Api (Semana 14)

| Endpoint | Sin token | Recepcionista | Entrenador |
|---|---|---|---|
| POST /api/auth/registro, POST /api/auth/login | Sí | Sí | Sí |
| GET /api/auth/perfil, GET de socios y membresías | No (401) | Sí | Sí |
| POST, PUT, DELETE /api/socios y /api/membresias | No (401) | Sí | No (403) |

El registro público crea usuarios con el rol Entrenador.

## Cómo ejecutarlo en tu equipo

1. Crear la base local con sus datos de ejemplo:

   ```
   sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i Scripts\GimnasioDB.sql
   sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i Scripts\Usuarios.sql
   ```

2. Guardar los secretos con user-secrets (no se suben al repositorio). La clave JWT debe ser **la misma** en los tres proyectos y tener al menos 32 caracteres:

   ```
   dotnet user-secrets set "ConnectionStrings:Default" "Server=.\SQLEXPRESS;Database=GimnasioDB;Trusted_Connection=True;TrustServerCertificate=True;" --project Gimnasio.Api
   dotnet user-secrets set "Jwt:Clave" "<clave secreta>" --project Gimnasio.Api
   dotnet user-secrets set "Jwt:Clave" "<clave secreta>" --project Entrenadores.Api
   dotnet user-secrets set "Jwt:Clave" "<clave secreta>" --project GatewayApi
   ```

3. Ejecutar los tres servicios, cada uno en su propia terminal (en Visual Studio: clic derecho en la solución → *Configurar proyectos de inicio* → *Varios proyectos*):

   ```
   dotnet run --project Gimnasio.Api --launch-profile http
   dotnet run --project Entrenadores.Api
   dotnet run --project GatewayApi
   ```

4. Probar todo por el gateway con `GatewayApi/GatewayApi.http`: 200, 201, 204, 401, 403, 404 y 502. La sección *Preparación* registra dos usuarios de prueba; después se promueve el de recepción con `Scripts\PromoverRecepcionista.sql`:

   ```
   sqlcmd -S .\SQLEXPRESS -E -C -i Scripts\PromoverRecepcionista.sql
   ```

   Para el 502, detén `Entrenadores.Api` y llama a `/gateway/entrenadores`. El archivo también llama directo a `Entrenadores.Api` sin token para comprobar que responde 401.

## Despliegue en la nube

| Servicio | Dirección pública | Proveedor (plan gratuito) |
|---|---|---|
| `GatewayApi` | https://gateway-gimnasio-s15.onrender.com/gateway | Render, servicio web Docker (`GatewayApi/Dockerfile`) |
| `Entrenadores.Api` | https://entrenadores-s15.onrender.com/api/entrenadores | Render, servicio web Docker (`Entrenadores.Api/Dockerfile`) |
| `Gimnasio.Api` | http://gimnasio-s15.runasp.net | MonsterASP.NET, sitio .NET 10 en IIS |
| Base de datos | (solo accesible para la API y por acceso remoto) | MonsterASP.NET, SQL Server |

> Las direcciones dependen del nombre con que se cree cada servicio. Si cambian, actualízalas en `GatewayApi/ocelot.Production.json` (hosts y `BaseUrl`), en esta tabla y en `GatewayApi/GatewayApi.http`.

**Por qué estos proveedores:** MonsterASP.NET ofrece gratis un sitio ASP.NET Core y una base **SQL Server**, así que `Gimnasio.Api` y su script se publican sin cambiar el proveedor de EF Core. Su plan gratuito permite un solo sitio, por eso el gateway y `Entrenadores.Api` van en Render, que despliega contenedores Docker desde GitHub con HTTPS incluido.

**Pasos:**

1. **Base de datos (MonsterASP):** crear la base SQL Server, activar el acceso remoto y ejecutar `Scripts/GimnasioDB.nube.sql` (igual que los dos scripts locales, sin `CREATE DATABASE` ni `USE`):

   ```
   sqlcmd -S <servidor>.public.databaseasp.net,1433 -U <usuario> -d <base> -N -C -f 65001 -i Scripts\GimnasioDB.nube.sql
   ```

2. **Gimnasio.Api (MonsterASP):** publicar desde Visual Studio con el perfil de *Web Deploy* que descarga el panel, y en *Scripting → Environment variables* definir `ConnectionStrings__Default`, `Jwt__Clave` y `ASPNETCORE_ENVIRONMENT=Production`.
3. **Entrenadores.Api y GatewayApi (Render):** *New → Web Service* desde el repositorio de GitHub, *Language: Docker*, *Root Directory* `Entrenadores.Api` o `GatewayApi`, plan *Free*. En *Environment Variables* de cada uno: `Jwt__Clave`. El `Dockerfile` ya fija `ASPNETCORE_ENVIRONMENT=Production`, así que el gateway carga `ocelot.Production.json`.
4. Registrar los usuarios de prueba por el gateway publicado y ejecutar `Scripts/PromoverRecepcionista.sql` sobre la base de la nube (sin la línea `USE`, con `-d <base>`).

**Rutas en la nube (`ocelot.Production.json`):** las mismas de la tabla local, pero hacia `http://gimnasio-s15.runasp.net:80` (`Gimnasio.Api`) y `https://entrenadores-s15.onrender.com:443` (`Entrenadores.Api`). `BaseUrl` = `https://gateway-gimnasio-s15.onrender.com`. El subdominio gratuito `runasp.net` no incluye HTTPS, por eso el tramo gateway → `Gimnasio.Api` usa `http` y el puerto 80.

**Secretos:** la clave JWT y la cadena de conexión no están en el repositorio (en `appsettings.json` la clave está vacía). En local van en user-secrets y en la nube como variables de entorno. La clave JWT de la nube es la misma en los tres servicios.

**El 502 en la nube:** en tu equipo, si `Entrenadores.Api` está detenido nadie escucha en su puerto y Ocelot responde 502 Bad Gateway. En Render, aunque el servicio esté suspendido responde el proxy de Render (503, con la cabecera `x-render-routing`). Para que el cliente reciba lo mismo en los dos casos, el gateway registra un manejador global de Ocelot (`GatewayApi/Manejadores/ServicioNoDisponibleHandler.cs`) que, si la respuesta trae esa cabecera, responde 502. Para probarlo, suspende el servicio en Render (*Settings → Suspend Web Service*) y llama a `/gateway/entrenadores`.

En los planes gratuitos el primer request puede tardar alrededor de un minuto, porque el servicio se reactiva tras estar inactivo.
