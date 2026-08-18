namespace IntegraLog.Dominio.Despachos;

public readonly record struct DespachoId(Guid Valor)
{
    public static DespachoId Nuevo() => new(Guid.NewGuid());

    public override string ToString() => Valor.ToString();
}
