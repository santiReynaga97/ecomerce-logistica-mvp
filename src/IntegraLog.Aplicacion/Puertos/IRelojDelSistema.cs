namespace IntegraLog.Aplicacion.Puertos;

public interface IRelojDelSistema
{
    DateTimeOffset Ahora { get; }
}
