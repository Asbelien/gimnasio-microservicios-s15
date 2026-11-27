using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace GatewayApi.Inicio;

// Respuesta de GET / y GET /gateway, para quien abra el enlace del gateway en el navegador.
// Lista las rutas leídas de ocelot.json (siempre coincide con la tabla de rutas) y solo muestra
// el lado del cliente (upstream): las direcciones internas de los servicios no se exponen.
public static class PaginaDeInicio
{
    private static readonly JsonSerializerOptions Opciones = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    public static bool EsInicio(HttpContext contexto)
    {
        var ruta = contexto.Request.Path.Value?.TrimEnd('/') ?? string.Empty;
        return HttpMethods.IsGet(contexto.Request.Method) && ruta is "" or "/gateway";
    }

    public static Task EscribirAsync(HttpContext contexto, IConfiguration configuracion)
    {
        var rutas = configuracion.GetSection("Routes").GetChildren()
            .Select(ruta => new
            {
                metodos = ruta.GetSection("UpstreamHttpMethod").Get<string[]>() ?? [],
                ruta = ruta["UpstreamPathTemplate"],
                requiereToken = ruta.GetSection("AuthenticationOptions").Exists()
            });

        var inicio = new
        {
            servicio = "API Gateway del gimnasio (Ocelot)",
            descripcion = "Único punto de entrada a Gimnasio.Api (autenticación, socios y membresías) y a Entrenadores.Api (staff de entrenadores).",
            comoUsar = "Obtén un token con POST /gateway/auth/login y envíalo en el encabezado Authorization: Bearer TU_TOKEN. "
                + "Las rutas con requiereToken = true las valida el gateway; el rol lo valida Gimnasio.Api.",
            rutas
        };

        return contexto.Response.WriteAsJsonAsync(inicio, Opciones);
    }
}
