namespace IntegraLog.Aplicacion.Puertos;

public interface IEstadoDeLaBaseDeDatos
{
    Task<bool> RespondeAsync(CancellationToken cancelacion);
}
