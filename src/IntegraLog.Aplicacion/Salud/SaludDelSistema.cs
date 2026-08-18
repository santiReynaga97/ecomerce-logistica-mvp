namespace IntegraLog.Aplicacion.Salud;

public sealed record SaludDelSistema(bool BaseDeDatosResponde, DateTimeOffset ConsultadaEl)
{
    public bool EstaSano => BaseDeDatosResponde;
}
