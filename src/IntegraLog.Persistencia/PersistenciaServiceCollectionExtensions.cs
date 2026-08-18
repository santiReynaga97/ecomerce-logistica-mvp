using IntegraLog.Aplicacion.Puertos;
using Microsoft.Extensions.DependencyInjection;

namespace IntegraLog.Persistencia;

public static class PersistenciaServiceCollectionExtensions
{
    public static IServiceCollection AgregarPersistencia(
        this IServiceCollection servicios,
        string cadenaDeConexion)
    {
        servicios.AddNpgsqlDataSource(cadenaDeConexion);
        servicios.AddScoped<IEstadoDeLaBaseDeDatos, EstadoDeLaBaseDeDatosEnPostgres>();

        return servicios;
    }
}
