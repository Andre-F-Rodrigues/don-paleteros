using System.Net;
using System.Net.Http.Json;
using DonPaleteros.Api.Autenticacao;
using DonPaleteros.Infrastructure.Identidade;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace DonPaleteros.Integration.Tests.Api;

/// <summary>A API como roda no container: chaves do cookie num volume e o Caddy na frente.</summary>
[Collection(BancoCollection.Nome)]
public sealed class HospedagemApiTests(PostgresFixture banco) : IDisposable
{
    private const string RedeDoCaddy = "10.20.0.0/16";

    private readonly DirectoryInfo _volume = Directory.CreateTempSubdirectory("don-paleteros-chaves-");

    public void Dispose() => _volume.Delete(recursive: true);

    private static Task<HttpResponseMessage> LoginAsync(HttpClient cliente, string email, string senha) =>
        cliente.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, senha));

    private async Task<(string Email, string Senha)> CriarUsuarioAsync()
    {
        var email = $"{Guid.NewGuid():N}@teste.local";
        var senha = Guid.NewGuid().ToString("N");
        await banco.CriarUsuarioAsync(email, senha, Perfis.Producao);
        return (email, senha);
    }

    private static string CookieDe(HttpResponseMessage resposta) =>
        resposta.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("don_paleteros=", StringComparison.Ordinal));

    [Fact]
    public async Task Com_as_chaves_no_volume_o_login_sobrevive_a_um_restart()
    {
        var (email, senha) = await CriarUsuarioAsync();
        var noVolume = new Dictionary<string, string> { ["DataProtection:PastaDasChaves"] = _volume.FullName };

        string cookie;
        await using (var antes = banco.CriarOutraApi(noVolume))
        {
            using var cliente = antes.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
            cookie = CookieDe(await LoginAsync(cliente, email, senha)).Split(';')[0];
        }

        Assert.NotEmpty(_volume.GetFiles("key-*.xml"));

        await using var depois = banco.CriarOutraApi(noVolume);
        Assert.Equal(HttpStatusCode.OK, await EuAsync(depois, cookie));

        // O controle: uma API com outras chaves (o que acontecia a cada restart) não reconhece o cookie.
        var outroVolume = Directory.CreateTempSubdirectory("don-paleteros-chaves-");
        try
        {
            await using var semAsChaves = banco.CriarOutraApi(new Dictionary<string, string> { ["DataProtection:PastaDasChaves"] = outroVolume.FullName });
            Assert.Equal(HttpStatusCode.Unauthorized, await EuAsync(semAsChaves, cookie));
        }
        finally
        {
            outroVolume.Delete(recursive: true);
        }
    }

    private static async Task<HttpStatusCode> EuAsync(WebApplicationFactory<Program> api, string cookie)
    {
        using var cliente = api.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var pedido = new HttpRequestMessage(HttpMethod.Get, "/api/auth/eu");
        pedido.Headers.Add("Cookie", cookie);
        return (await cliente.SendAsync(pedido)).StatusCode;
    }

    [Fact]
    public async Task Atras_do_Caddy_o_limite_de_login_conta_por_IP_real()
    {
        await using var api = AtrasDeUmProxy("10.20.0.5");
        using var cliente = api.CreateClient();

        var mesmaPessoa = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
        {
            mesmaPessoa.Add(await LoginErradoAsync(cliente, deIp: "203.0.113.1"));
        }

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], mesmaPessoa);

        // Outro tablet, atrás do mesmo proxy, não paga pelo primeiro.
        Assert.Equal(HttpStatusCode.Unauthorized, await LoginErradoAsync(cliente, deIp: "203.0.113.2"));
    }

    [Fact]
    public async Task Um_X_Forwarded_For_de_fora_da_rede_do_Caddy_e_ignorado()
    {
        await using var api = AtrasDeUmProxy("192.0.2.9");
        using var cliente = api.CreateClient();

        // Inventar um IP novo a cada tentativa não escapa do limite: conta o IP de quem conectou.
        var respostas = new List<HttpStatusCode>();
        for (var i = 1; i <= 3; i++)
        {
            respostas.Add(await LoginErradoAsync(cliente, deIp: $"203.0.113.{i}"));
        }

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], respostas);
    }

    [Fact]
    public async Task Com_o_HTTPS_terminado_no_Caddy_o_cookie_sai_como_Secure()
    {
        var (email, senha) = await CriarUsuarioAsync();
        await using var api = AtrasDeUmProxy("10.20.0.5");
        using var cliente = api.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        using var pedido = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = JsonContent.Create(new LoginRequest(email, senha)) };
        pedido.Headers.Add("X-Forwarded-Proto", "https");
        var resposta = await cliente.SendAsync(pedido);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains("secure", CookieDe(resposta), StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<HttpStatusCode> LoginErradoAsync(HttpClient cliente, string deIp)
    {
        using var pedido = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest($"{Guid.NewGuid():N}@teste.local", "qualquer-coisa-errada")),
        };
        pedido.Headers.Add("X-Forwarded-For", deIp);
        return (await cliente.SendAsync(pedido)).StatusCode;
    }

    /// <summary>A API confiando na rede do Caddy, recebendo conexões de <paramref name="ipDoProxy"/>.</summary>
    private WebApplicationFactory<Program> AtrasDeUmProxy(string ipDoProxy) =>
        banco.CriarOutraApi(new Dictionary<string, string>
            {
                ["Proxy:RedesConfiaveis:0"] = RedeDoCaddy,
                ["Login:TentativasPorMinuto"] = "2",
            })
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddSingleton<IStartupFilter>(new ConexaoDe(IPAddress.Parse(ipDoProxy)))));

    /// <summary>O TestServer não tem IP de origem; aqui toda conexão vem do "proxy".</summary>
    private sealed class ConexaoDe(IPAddress ip) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((contexto, proximo) =>
            {
                contexto.Connection.RemoteIpAddress = ip;
                return proximo(contexto);
            });
            next(app);
        };
    }
}
