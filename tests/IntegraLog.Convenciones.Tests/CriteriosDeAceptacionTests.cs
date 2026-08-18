using FluentAssertions;
using Xunit;

namespace IntegraLog.Convenciones.Tests;

public class CriteriosDeAceptacionTests
{
    private const int CasosDeUsoEnLaEspecificacion = 8;

    // Un caso de uso entra acá cuando se cierra su rebanada. Desde ese momento la cobertura completa
    // de sus criterios deja de ser una intención y pasa a ser obligatoria. Ver ESTADO.md.
    private static readonly string[] CasosDeUsoImplementados = [];

    [Fact]
    public void La_especificacion_funcional_declara_los_ocho_casos_de_uso_con_sus_criterios()
    {
        var criteriosPorCasoDeUso = EspecificacionFuncional.LeerCriteriosPorCasoDeUso();

        criteriosPorCasoDeUso.Should().HaveCount(CasosDeUsoEnLaEspecificacion);
        criteriosPorCasoDeUso.Should().OnlyContain(casoYCriterios => casoYCriterios.Value.Count > 0);
    }

    [Fact]
    public void Ningun_test_declara_un_criterio_que_ya_no_existe_en_la_especificacion()
    {
        var criteriosPorCasoDeUso = EspecificacionFuncional.LeerCriteriosPorCasoDeUso();

        var declaracionesHuerfanas =
            from declaracion in CriteriosDeclaradosPorLosTests.Leer()
            where !LoCubre(criteriosPorCasoDeUso, declaracion)
            select $"{declaracion.Test} apunta a {declaracion.CasoDeUso}: \"{declaracion.Fragmento}\"";

        Listar(declaracionesHuerfanas).Should().BeEmpty(
            "un test que apunta a un criterio inexistente significa que la especificación cambió y el test quedó atrás");
    }

    [Fact]
    public void Los_casos_de_uso_cerrados_tienen_todos_sus_criterios_cubiertos()
    {
        var criteriosPorCasoDeUso = EspecificacionFuncional.LeerCriteriosPorCasoDeUso();
        var declaraciones = CriteriosDeclaradosPorLosTests.Leer();

        var criteriosSinPrueba =
            from casoDeUso in CasosDeUsoImplementados
            from criterio in criteriosPorCasoDeUso[casoDeUso]
            where !declaraciones.Any(declaracion => declaracion.CasoDeUso == casoDeUso
                && criterio.Contains(declaracion.Fragmento, StringComparison.Ordinal))
            select $"{casoDeUso}: {criterio}";

        Listar(criteriosSinPrueba).Should().BeEmpty();
    }

    // FluentAssertions muestra sólo el primer elemento de una colección vacía esperada,
    // y acá interesa ver de una todo lo que falta.
    private static string Listar(IEnumerable<string> renglones) =>
        string.Join(Environment.NewLine, renglones);

    private static bool LoCubre(
        IReadOnlyDictionary<string, IReadOnlyList<string>> criteriosPorCasoDeUso,
        CriterioDeclarado declaracion) =>
        criteriosPorCasoDeUso.TryGetValue(declaracion.CasoDeUso, out var criterios)
        && criterios.Any(criterio => criterio.Contains(declaracion.Fragmento, StringComparison.Ordinal));
}
