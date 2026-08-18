using IntegraLog.Aplicacion.Puertos;
using Npgsql;

namespace IntegraLog.Persistencia;

public sealed class EstadoDeLaBaseDeDatosEnPostgres : IEstadoDeLaBaseDeDatos
{
    private const string ConsultaMasBarataPosible = "SELECT 1";

    private readonly NpgsqlDataSource _origenDeDatos;

    public EstadoDeLaBaseDeDatosEnPostgres(NpgsqlDataSource origenDeDatos)
    {
        _origenDeDatos = origenDeDatos;
    }

    public async Task<bool> RespondeAsync(CancellationToken cancelacion)
    {
        // Una sonda de salud informa, no propaga: si la base esta caida el endpoint
        // tiene que responder 503, no romperse con un 500.
        try
        {
            await using var comando = _origenDeDatos.CreateCommand(ConsultaMasBarataPosible);
            await comando.ExecuteScalarAsync(cancelacion);

            return true;
        }
        catch (Exception error) when (error is NpgsqlException or TimeoutException)
        {
            return false;
        }
    }
}
