using FluentAssertions;
using IntegraLog.Aplicacion.Salud;
using IntegraLog.Aplicacion.Tests.Dobles;
using Xunit;

namespace IntegraLog.Aplicacion.Tests.Salud;

public class ConsultarSaludTests
{
    private static readonly DateTimeOffset Momento = new(2026, 8, 17, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Cuando_la_base_de_datos_responde_el_sistema_esta_sano()
    {
        var consultarSalud = new ConsultarSalud(BaseDeDatosQue.Responde(), new RelojFijo(Momento));

        var salud = await consultarSalud.Ejecutar(CancellationToken.None);

        salud.EstaSano.Should().BeTrue();
        salud.ConsultadaEl.Should().Be(Momento);
    }

    [Fact]
    public async Task Cuando_la_base_de_datos_no_responde_el_sistema_no_esta_sano()
    {
        var consultarSalud = new ConsultarSalud(BaseDeDatosQue.NoResponde(), new RelojFijo(Momento));

        var salud = await consultarSalud.Ejecutar(CancellationToken.None);

        salud.EstaSano.Should().BeFalse();
    }
}
