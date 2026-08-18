namespace IntegraLog.Aplicacion.Puertos;

public sealed class RelojDelSistema : IRelojDelSistema
{
    public DateTimeOffset Ahora => DateTimeOffset.UtcNow;
}
