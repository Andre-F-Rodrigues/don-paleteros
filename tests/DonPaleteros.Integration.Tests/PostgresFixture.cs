using System.Net.Http.Json;
using DonPaleteros.Api.Autenticacao;
using DonPaleteros.Infrastructure.Identidade;
using DonPaleteros.Infrastructure.Persistencia;
using DonPaleteros.Integration.Tests.Api;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace DonPaleteros.Integration.Tests;

/// <summary>
/// Um Postgres 18 descartável para toda a execução, com a migration real aplicada, e a API
/// apontada para ele. Os testes compartilham o banco: cada cenário usa nomes e datas próprios.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    /// <summary>O "agora" da API nos testes: 10/11/2026 às 11h em Madrid.</summary>
    public static readonly DateTimeOffset AgoraDaApi = new(2026, 11, 10, 10, 0, 0, TimeSpan.Zero);

    public static readonly DateOnly HojeDaApi = new(2026, 11, 10);

    public const string EmailDoAdmin = "admin@teste.local";

    // Gerada a cada execução: não existe senha de teste fixa em lugar nenhum.
    private static readonly string SenhaDoAdmin = Guid.NewGuid().ToString("N");

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine")
        .WithDatabase("don_paleteros")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private ApiFactory? _api;
    private HttpClient? _admin;

    public string ConnectionString => _container.GetConnectionString();

    private ApiFactory Api => _api ?? throw new InvalidOperationException("A fixture ainda não foi iniciada.");

    public DonPaleterosDbContext CriarContexto(string? connectionString = null)
    {
        var options = new DbContextOptionsBuilder<DonPaleterosDbContext>();
        ConfiguracaoDoBanco.Configurar(options, connectionString ?? ConnectionString);
        return new DonPaleterosDbContext(options.Options);
    }

    /// <summary>Um cliente já logado como admin, compartilhado pelos testes.</summary>
    public HttpClient CriarCliente() => _admin ?? throw new InvalidOperationException("A fixture ainda não foi iniciada.");

    public HttpClient CriarClienteAnonimo() => Api.CreateClient();

    public async Task<HttpClient> LogarAsync(string email, string senha)
    {
        var cliente = Api.CreateClient();
        var resposta = await cliente.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, senha));
        resposta.EnsureSuccessStatusCode();
        return cliente;
    }

    public async Task CriarUsuarioAsync(string email, string senha, string perfil)
    {
        using var escopo = Api.Services.CreateScope();
        var usuarios = escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var usuario = new Usuario { UserName = email, Email = email, EmailConfirmed = true, Nome = email };
        var criacao = await usuarios.CreateAsync(usuario, senha);
        Assert.True(criacao.Succeeded, string.Join(" ", criacao.Errors.Select(e => e.Description)));
        await usuarios.AddToRoleAsync(usuario, perfil);
    }

    /// <summary>Uma segunda API no mesmo banco, com outras configurações (o limite de login, por exemplo).</summary>
    public ApiFactory CriarOutraApi(IReadOnlyDictionary<string, string> configuracoes) =>
        new(ConnectionString, new TempoFixo(AgoraDaApi), configuracoes);

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using (var contexto = CriarContexto())
        {
            await contexto.Database.MigrateAsync();
        }

        // O admin nasce do PrimeiroAdmin, na subida da API, como em produção.
        _api = new ApiFactory(ConnectionString, new TempoFixo(AgoraDaApi), new Dictionary<string, string>
        {
            ["Admin:Email"] = EmailDoAdmin,
            ["Admin:Senha"] = SenhaDoAdmin,
            ["Login:TentativasPorMinuto"] = "100000",
        });
        _admin = await LogarAsync(EmailDoAdmin, SenhaDoAdmin);
    }

    public async Task DisposeAsync()
    {
        _admin?.Dispose();
        if (_api is not null)
        {
            await _api.DisposeAsync();
        }

        await _container.DisposeAsync();
    }
}

[CollectionDefinition(Nome)]
public sealed class BancoCollection : ICollectionFixture<PostgresFixture>
{
    public const string Nome = "Banco";
}
