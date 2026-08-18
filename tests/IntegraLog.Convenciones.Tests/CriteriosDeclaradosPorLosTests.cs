using System.Reflection;
using System.Text.RegularExpressions;
using Xunit;

namespace IntegraLog.Convenciones.Tests;

internal sealed record CriterioDeclarado(string Test, string CasoDeUso, string Fragmento);

internal static class CriteriosDeclaradosPorLosTests
{
    private static readonly Regex NombreDeCasoDeUso = new(@"^CU-\d{2}$", RegexOptions.Compiled);

    private static readonly Assembly[] Suites =
    [
        typeof(global::IntegraLog.Dominio.Tests.ArquitecturaTests).Assembly,
        typeof(global::IntegraLog.Aplicacion.Tests.ArquitecturaTests).Assembly,
        typeof(global::IntegraLog.Integracion.Tests.EstadoDeLaBaseDeDatosEnPostgresTests).Assembly
    ];

    // Un test declara qué criterio verifica con [Trait("CU-02", "fragmento del criterio")].
    // TraitAttribute no expone sus argumentos como propiedades, así que se leen de los metadatos.
    public static IReadOnlyList<CriterioDeclarado> Leer() =>
    [
        ..from suite in Suites
          from tipo in suite.GetTypes()
          from metodo in tipo.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
          from atributo in metodo.GetCustomAttributesData()
          where atributo.AttributeType == typeof(TraitAttribute) && atributo.ConstructorArguments.Count == 2
          let casoDeUso = (string)atributo.ConstructorArguments[0].Value!
          let fragmento = (string)atributo.ConstructorArguments[1].Value!
          where NombreDeCasoDeUso.IsMatch(casoDeUso)
          select new CriterioDeclarado(
              $"{tipo.Name}.{metodo.Name}",
              casoDeUso,
              EspecificacionFuncional.Normalizar(fragmento))
    ];
}
