using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var jwt = builder.Configuration.GetSection("Jwt");
var clave = jwt["Clave"];

if (string.IsNullOrWhiteSpace(clave) || clave.Length < 32)
    throw new InvalidOperationException(
        "Falta Jwt:Clave en los secretos de usuario o tiene menos de 32 caracteres.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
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

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

var entrenadores = new List<Entrenador>
{
    new(1, "Carlos Ramírez", "Musculación", "Mañana"),
    new(2, "Lucía Torres", "Cardio y funcional", "Tarde"),
    new(3, "Jorge Salazar", "Crossfit", "Noche"),
    new(4, "María Paredes", "Yoga y movilidad", "Mañana")
};

app.MapGet("/api/entrenadores", () => Results.Ok(entrenadores))
    .RequireAuthorization();

app.MapGet("/api/entrenadores/{id:int}", (int id) =>
{
    var entrenador = entrenadores.FirstOrDefault(e => e.Id == id);
    return entrenador is null ? Results.NotFound() : Results.Ok(entrenador);
})
.RequireAuthorization();

app.Run();

record Entrenador(int Id, string Nombre, string Especialidad, string Turno);