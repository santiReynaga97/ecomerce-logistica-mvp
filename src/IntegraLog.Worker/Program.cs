using IntegraLog.Aplicacion.Puertos;
using IntegraLog.Persistencia;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

const string NombreDeLaConexion = "IntegraLog";

var builder = Host.CreateApplicationBuilder(args);

var cadenaDeConexion = builder.Configuration.GetConnectionString(NombreDeLaConexion)
    ?? throw new InvalidOperationException(
        $"Falta la cadena de conexion '{NombreDeLaConexion}'. El worker no puede tomar trabajo sin la bandeja.");

builder.Services.AgregarPersistencia(cadenaDeConexion);
builder.Services.AddSingleton<IRelojDelSistema, RelojDelSistema>();

var host = builder.Build();

host.Run();
