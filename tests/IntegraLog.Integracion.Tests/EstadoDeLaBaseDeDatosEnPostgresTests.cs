using FluentAssertions;
using IntegraLog.Persistencia;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace IntegraLog.Integracion.Tests;

public class EstadoDeLaBaseDeDatosEnPostgresTests : IAsyncLifetime
{
    private const string PuertoDondeNoEscuchaNadie = "1";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task La_base_de_datos_responde_cuando_postgresql_esta_disponible()
    {
        await using var origenDeDatos = NpgsqlDataSource.Create(_postgres.GetConnectionString());
        var baseDeDatos = new EstadoDeLaBaseDeDatosEnPostgres(origenDeDatos);

        var responde = await baseDeDatos.RespondeAsync(CancellationToken.None);

        responde.Should().BeTrue();
    }

    [Fact]
    public async Task La_base_de_datos_no_responde_cuando_no_hay_nadie_escuchando()
    {
        await using var origenDeDatos = NpgsqlDataSource.Create(
            $"Host=localhost;Port={PuertoDondeNoEscuchaNadie};Database=integralog;Username=integralog;Password=integralog;Timeout=2");
        var baseDeDatos = new EstadoDeLaBaseDeDatosEnPostgres(origenDeDatos);

        var responde = await baseDeDatos.RespondeAsync(CancellationToken.None);

        responde.Should().BeFalse();
    }
}
