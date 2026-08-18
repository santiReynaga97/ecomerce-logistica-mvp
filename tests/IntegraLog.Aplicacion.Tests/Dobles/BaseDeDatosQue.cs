using IntegraLog.Aplicacion.Puertos;

namespace IntegraLog.Aplicacion.Tests.Dobles;

internal sealed class BaseDeDatosQue : IEstadoDeLaBaseDeDatos
{
    private readonly bool _responde;

    private BaseDeDatosQue(bool responde)
    {
        _responde = responde;
    }

    public static BaseDeDatosQue Responde() => new(responde: true);

    public static BaseDeDatosQue NoResponde() => new(responde: false);

    public Task<bool> RespondeAsync(CancellationToken cancelacion) => Task.FromResult(_responde);
}
