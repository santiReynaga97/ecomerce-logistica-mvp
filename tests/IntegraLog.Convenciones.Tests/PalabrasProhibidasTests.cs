using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace IntegraLog.Convenciones.Tests;

public class PalabrasProhibidasTests
{
    private static readonly string[] Nucleo =
        ["IntegraLog.Dominio", "IntegraLog.Aplicacion"];

    private static readonly string[] TodasLasCapas =
        ["IntegraLog.Dominio", "IntegraLog.Aplicacion", "IntegraLog.Tiendanube", "IntegraLog.Persistencia"];

    private static readonly string[] ProhibidasEnTodasLasCapas =
        ["Helper", "Util", "Common", "Shared", "Data", "Info", "Item", "Object", "flag", "check", "temp", "aux"];

    // docs/02 prohíbe estas "de dominio". En un adaptador, ServiceCollection o Handler son nombres
    // del framework y no del negocio; renombrarlos sólo escondería el idioma de la plataforma.
    private static readonly string[] ProhibidasSoloEnElNucleo =
        ["Manager", "Service", "Processor", "Handler", "Status"];

    [Fact]
    public void Ninguna_capa_usa_las_palabras_que_son_cajones()
    {
        var nombres = TodasLasCapas.SelectMany(capa => NombresQueUsan(capa, ProhibidasEnTodasLasCapas));

        Listar(nombres).Should().BeEmpty();
    }

    [Fact]
    public void El_dominio_y_la_aplicacion_no_usan_nombres_que_describen_sin_decir_que_hacen()
    {
        var nombres = Nucleo.SelectMany(capa => NombresQueUsan(capa, ProhibidasSoloEnElNucleo));

        Listar(nombres).Should().BeEmpty();
    }

    // FluentAssertions muestra sólo el primer elemento de una colección vacía esperada,
    // y quien rompe la convención quiere ver de una todos los nombres que tiene que cambiar.
    private static string Listar(IEnumerable<string> nombres) =>
        string.Join(Environment.NewLine, nombres);

    private static IReadOnlyList<string> NombresQueUsan(string capa, string[] prohibidas) =>
    [
        ..from tipo in Assembly.Load(capa).GetTypes()
          where EsNuestro(tipo)
          from nombre in NombresDeclaradosEn(tipo)
          where Palabras(nombre).Any(palabra => prohibidas.Contains(palabra, StringComparer.OrdinalIgnoreCase))
          select $"{tipo.FullName}: {nombre}"
    ];

    private static bool EsNuestro(Type tipo) =>
        !tipo.Name.StartsWith('<')
        && tipo.GetCustomAttribute<CompilerGeneratedAttribute>() is null;

    private static IEnumerable<string> NombresDeclaradosEn(Type tipo)
    {
        yield return tipo.Name;

        var declarados = tipo.GetMembers(
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.DeclaredOnly);

        foreach (var miembro in declarados)
        {
            if (miembro.Name.StartsWith('<')) continue;
            if (miembro is MethodBase { IsSpecialName: true }) continue;

            yield return miembro.Name;
        }
    }

    private static IEnumerable<string> Palabras(string nombre) =>
        Regex.Split(nombre.TrimStart('I', '_'), @"_|(?<!^)(?=[A-Z])")
            .Where(palabra => palabra.Length > 0);
}
