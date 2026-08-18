using IntegraLog.Aplicacion.Puertos;

namespace IntegraLog.Aplicacion.Tests.Dobles;

internal sealed class RelojFijo : IRelojDelSistema
{
    public RelojFijo(DateTimeOffset ahora)
    {
        Ahora = ahora;
    }

    public DateTimeOffset Ahora { get; }
}
