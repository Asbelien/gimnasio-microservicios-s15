using System.Text;
using GatewayApi.Inicio;
using GatewayApi.Manejadores;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Tabla de rutas del gateway (upstream -> downstream).
// En tu equipo se usa ocelot.json (servicios en localhost); en la nube (entorno Production), ocelot.Production.json.
var archivoRutas = builder.Environment.IsProduction() ? "ocelot.Production.json" : "ocelot.json";
builder.Configuration.AddJsonFile(archivoRutas, optional: false, reloadOnChange: true);

// Misma clave, emisor y audiencia que Gimnasio.Api. La clave va en user-secrets o en una variable de entorno (Jwt__Clave).
var jwt = builder.Configuration.GetSection("Jwt");
var clave = jwt["Clave"];

if (string.IsNullOrWhiteSpace(clave) || clave.Length < 32)
    throw new InvalidOperationException(
        "Falta Jwt:Clave en los secretos de usuario o tiene menos de 32 caracteres. Debe ser la misma que usa Gimnasio.Api.");

// Esquema "Bearer": las rutas de ocelot.json con AuthenticationOptions validan el token antes de reenviar.
// El gateway solo comprueba que el token sea válido; el rol lo sigue exigiendo Gimnasio.Api.
builder.Services
    .AddAuthentication()
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Emisor"],

            ValidateAudience = true,
            ValidAudience = jwt["Audiencia"],

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave)),

            RoleClaimType = "role",
            NameClaimType = "email"
        };
    });

// Ocelot con un manejador global: si en la nube el microservicio está suspendido, responde 502 igual que en local.
builder.Services
    .AddOcelot(builder.Configuration)
    .AddDelegatingHandler<ServicioNoDisponibleHandler>(global: true);

var app = builder.Build();

// GET / y GET /gateway: página de inicio con las rutas del gateway. Se responde antes de Ocelot.
app.MapWhen(PaginaDeInicio.EsInicio, rama =>
    rama.Run(contexto => PaginaDeInicio.EscribirAsync(contexto, app.Configuration)));

await app.UseOcelot();

await app.RunAsync();
