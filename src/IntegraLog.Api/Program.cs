using System.Text.Json;
using IntegraLog.Aplicacion.Puertos;
using IntegraLog.Aplicacion.Salud;
using IntegraLog.Persistencia;

const string NombreDeLaConexion = "IntegraLog";

var builder = WebApplication.CreateBuilder(args);

var cadenaDeConexion = builder.Configuration.GetConnectionString(NombreDeLaConexion)
    ?? throw new InvalidOperationException(
        $"Falta la cadena de conexion '{NombreDeLaConexion}'. Sin base de datos no hay nada que servir.");

builder.Services.AgregarPersistencia(cadenaDeConexion);
builder.Services.AddSingleton<IRelojDelSistema, RelojDelSistema>();
builder.Services.AddScoped<ConsultarSalud>();

// El contrato del tablero usa snake_case en todos los campos, igual que la base y el dominio.
// Ver docs/06-contratos.md, parte 2.
builder.Services.ConfigureHttpJsonOptions(opciones =>
    opciones.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);

var app = builder.Build();

app.MapGet("/api/salud", async (ConsultarSalud consultarSalud, CancellationToken cancelacion) =>
{
    var salud = await consultarSalud.Ejecutar(cancelacion);

    return salud.EstaSano
        ? Results.Ok(salud)
        : Results.Json(salud, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();
