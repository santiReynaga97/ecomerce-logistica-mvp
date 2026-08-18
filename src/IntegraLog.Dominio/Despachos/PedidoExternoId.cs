namespace IntegraLog.Dominio.Despachos;

public readonly record struct PedidoExternoId(string Valor)
{
    public override string ToString() => Valor;
}
