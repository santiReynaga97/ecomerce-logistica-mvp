using FluentAssertions;
using IntegraLog.Aplicacion.Puertos;
using NetArchTest.Rules;
using Xunit;

namespace IntegraLog.Aplicacion.Tests;

public class ArquitecturaTests
{
    private static readonly string[] Infraestructura =
    [
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "System.Net.Http",
        "Npgsql"
    ];

    [Fact]
    public void La_capa_de_aplicacion_no_depende_de_infraestructura()
    {
        var resultado = Types.InAssembly(typeof(IRelojDelSistema).Assembly)
            .Should().NotHaveDependencyOnAny(Infraestructura)
            .GetResult();

        resultado.FailingTypeNames.Should().BeNullOrEmpty();
    }
}
