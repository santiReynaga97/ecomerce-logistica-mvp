using IntegraLog.Aplicacion.Puertos;

namespace IntegraLog.Aplicacion.Salud;

public sealed class ConsultarSalud
{
    private readonly IEstadoDeLaBaseDeDatos _baseDeDatos;
    private readonly IRelojDelSistema _reloj;

    public ConsultarSalud(IEstadoDeLaBaseDeDatos baseDeDatos, IRelojDelSistema reloj)
    {
        _baseDeDatos = baseDeDatos;
        _reloj = reloj;
    }

    public async Task<SaludDelSistema> Ejecutar(CancellationToken cancelacion)
    {
        var baseDeDatosResponde = await _baseDeDatos.RespondeAsync(cancelacion);

        return new SaludDelSistema(baseDeDatosResponde, _reloj.Ahora);
    }
}
