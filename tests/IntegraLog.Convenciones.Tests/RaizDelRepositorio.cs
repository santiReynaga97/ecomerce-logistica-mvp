namespace IntegraLog.Convenciones.Tests;

internal static class RaizDelRepositorio
{
    private const string ArchivoQueLaIdentifica = "IntegraLog.sln";

    public static DirectoryInfo Ubicar()
    {
        var directorio = new DirectoryInfo(AppContext.BaseDirectory);

        while (directorio is not null)
        {
            if (File.Exists(Path.Combine(directorio.FullName, ArchivoQueLaIdentifica)))
                return directorio;

            directorio = directorio.Parent;
        }

        throw new InvalidOperationException(
            $"No se encontró {ArchivoQueLaIdentifica} subiendo desde {AppContext.BaseDirectory}.");
    }
}
