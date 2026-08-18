using System.Text;
using System.Text.RegularExpressions;

namespace IntegraLog.Convenciones.Tests;

internal static class EspecificacionFuncional
{
    private const string RutaRelativa = "docs/03-especificacion-funcional.md";
    private const string TituloDeLaSeccionDeCriterios = "Criterios de aceptación";
    private const int LargoDelNombreDeCasoDeUso = 5;

    public static IReadOnlyDictionary<string, IReadOnlyList<string>> LeerCriteriosPorCasoDeUso()
    {
        var criteriosPorCasoDeUso = new Dictionary<string, List<string>>();
        var criterioEnCurso = new StringBuilder();

        string? casoDeUso = null;
        var dentroDeLosCriterios = false;

        void Volcar()
        {
            if (criterioEnCurso.Length == 0 || casoDeUso is null) return;

            criteriosPorCasoDeUso[casoDeUso].Add(Normalizar(criterioEnCurso.ToString()));
            criterioEnCurso.Clear();
        }

        foreach (var linea in File.ReadLines(Ruta()))
        {
            if (linea.StartsWith("## CU-", StringComparison.Ordinal))
            {
                Volcar();
                casoDeUso = linea.Substring(3, LargoDelNombreDeCasoDeUso);
                criteriosPorCasoDeUso[casoDeUso] = [];
                dentroDeLosCriterios = false;
                continue;
            }

            if (linea.StartsWith("### ", StringComparison.Ordinal))
            {
                Volcar();
                dentroDeLosCriterios = linea.Contains(TituloDeLaSeccionDeCriterios, StringComparison.Ordinal);
                continue;
            }

            if (!dentroDeLosCriterios || casoDeUso is null) continue;

            if (linea.StartsWith("- ", StringComparison.Ordinal))
            {
                Volcar();
                criterioEnCurso.Append(linea[2..].Trim());
                continue;
            }

            // Un criterio largo sigue en la línea de abajo con sangría de dos espacios.
            if (linea.StartsWith("  ", StringComparison.Ordinal) && criterioEnCurso.Length > 0)
            {
                criterioEnCurso.Append(' ').Append(linea.Trim());
                continue;
            }

            Volcar();
        }

        Volcar();

        return criteriosPorCasoDeUso.ToDictionary(
            casoYCriterios => casoYCriterios.Key,
            casoYCriterios => (IReadOnlyList<string>)casoYCriterios.Value);
    }

    public static string Normalizar(string texto)
    {
        var sinMarcado = texto
            .Replace("**", string.Empty)
            .Replace("`", string.Empty)
            .Replace("*", string.Empty);

        return Regex.Replace(sinMarcado, @"\s+", " ").Trim().TrimEnd('.').ToLowerInvariant();
    }

    private static string Ruta() =>
        Path.Combine(RaizDelRepositorio.Ubicar().FullName, RutaRelativa);
}
