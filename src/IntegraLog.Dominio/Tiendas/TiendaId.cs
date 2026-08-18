namespace IntegraLog.Dominio.Tiendas;

public readonly record struct TiendaId(Guid Valor)
{
    public static TiendaId Nuevo() => new(Guid.NewGuid());

    public override string ToString() => Valor.ToString();
}
