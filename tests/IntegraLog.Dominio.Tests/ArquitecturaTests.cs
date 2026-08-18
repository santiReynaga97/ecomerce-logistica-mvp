using FluentAssertions;
using IntegraLog.Dominio.Tiendas;
using NetArchTest.Rules;
using Xunit;

namespace IntegraLog.Dominio.Tests;

public class ArquitecturaTests
{
    private static readonly string[] Infraestructura =
    [
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "Microsoft.Extensions",
        "System.Net.Http",
        "Npgsql"
    ];

    [Fact]
    public void El_dominio_no_depende_de_infraestructura()
    {
        var resultado = Types.InAssembly(typeof(TiendaId).Assembly)
            .Should().NotHaveDependencyOnAny(Infraestructura)
            .GetResult();

        resultado.FailingTypeNames.Should().BeNullOrEmpty();
    }
}
