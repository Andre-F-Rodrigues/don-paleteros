using DonPaleteros.Api.MateriaPrima;
using DonPaleteros.Carga;
using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Receitas;
using DonPaleteros.Infrastructure.Identidade;
using Microsoft.EntityFrameworkCore;

namespace DonPaleteros.Integration.Tests.Api;

/// <summary>A ferramenta de carga contra a API de verdade, com um arquivo inventado (as receitas reais ficam fora do Git).</summary>
[Collection(BancoCollection.Nome)]
public sealed class CargaDeReceitasTests(PostgresFixture banco) : IDisposable
{
    private readonly List<HttpClient> _clientes = [];

    private sealed record Nomes(string Agua, string Acucar, string Coco, string Receita);

    private static Nomes NomesUnicos() =>
        new(Unico.Nome("Agua"), Unico.Nome("Azúcar"), Unico.Nome("Coco rallado"), Unico.Nome("Coco"));

    private static CargaValidada Arquivo(Nomes n) => LeitorDaCarga.Ler($$"""
        {
          "ingredientes": [
            { "nome": "{{n.Agua}}", "unidade": "Mililitro", "exigeLote": false },
            { "nome": "{{n.Acucar}}", "unidade": "Grama" },
            { "nome": "{{n.Coco}}", "unidade": "Grama" }
          ],
          "receitas": [
            {
              "nome": "{{n.Receita}}", "categoria": "Especiais", "rendimentoPorReceita": 30, "pasteuriza": true,
              "itens": [
                { "ingrediente": "{{n.Agua}}", "quantidade": 2000 },
                { "ingrediente": "{{n.Acucar}}", "quantidade": 200 },
                { "ingrediente": "{{n.Coco}}", "quantidade": 500, "etapa": "Decoracao" }
              ]
            }
          ]
        }
        """);

    private async Task<Carga.Carga> EntrarAsync(string perfil)
    {
        var email = $"{Guid.NewGuid():N}@teste.local";
        var senha = Guid.NewGuid().ToString("N");
        await banco.CriarUsuarioAsync(email, senha, perfil);

        var http = banco.CriarClienteAnonimo();
        _clientes.Add(http);
        var api = new ClienteDaApi(http);
        await api.EntrarAsync(email, senha, CancellationToken.None);
        return new Carga.Carga(api);
    }

    private async Task<(int Ingredientes, int Receitas)> ContarAsync(Nomes n)
    {
        await using var db = banco.CriarContexto();
        string[] ingredientes = [n.Agua, n.Acucar, n.Coco];
        return (await db.Ingredientes.CountAsync(i => ingredientes.Contains(i.Nome)),
            await db.Receitas.CountAsync(r => r.Nome == n.Receita));
    }

    [Fact]
    public async Task Rodar_duas_vezes_nao_duplica_nada()
    {
        var nomes = NomesUnicos();
        var carga = await EntrarAsync(Perfis.Admin);

        var primeira = await carga.ExecutarAsync(Arquivo(nomes), simular: false, CancellationToken.None);
        var segunda = await carga.ExecutarAsync(Arquivo(nomes), simular: false, CancellationToken.None);

        Assert.Equal([nomes.Agua, nomes.Acucar, nomes.Coco], primeira.IngredientesNovos);
        Assert.Equal([nomes.Receita], primeira.ReceitasNovas);
        Assert.Empty(segunda.IngredientesNovos);
        Assert.Empty(segunda.ReceitasNovas);
        Assert.Equal([nomes.Agua, nomes.Acucar, nomes.Coco], segunda.IngredientesExistentes);
        Assert.Equal([nomes.Receita], segunda.ReceitasExistentes);
        Assert.Equal((3, 1), await ContarAsync(nomes));

        await using var db = banco.CriarContexto();
        var receita = await db.Receitas.Include(r => r.Versoes).SingleAsync(r => r.Nome == nomes.Receita);
        var versao = Assert.Single(receita.Versoes);
        Assert.Equal((CategoriaReceita.Especiais, 30, true), (receita.Categoria, versao.RendimentoPorReceita, versao.Pasteuriza));
        Assert.Equal(3, versao.Itens.Count);
        Assert.Equal(EtapaReceita.Decoracao, Assert.Single(versao.Itens, i => i.Quantidade == 500).Etapa);
        Assert.False((await db.Ingredientes.SingleAsync(i => i.Nome == nomes.Agua)).ExigeLote);
    }

    [Fact]
    public async Task Simular_nao_grava_nada()
    {
        var nomes = NomesUnicos();
        var carga = await EntrarAsync(Perfis.Admin);

        var resultado = await carga.ExecutarAsync(Arquivo(nomes), simular: true, CancellationToken.None);

        Assert.Equal(3, resultado.IngredientesNovos.Count);
        Assert.Equal([nomes.Receita], resultado.ReceitasNovas);
        Assert.Equal((0, 0), await ContarAsync(nomes));
    }

    [Fact]
    public async Task Ingrediente_ja_cadastrado_em_outra_unidade_para_antes_de_gravar()
    {
        var nomes = NomesUnicos();
        var resposta = await banco.CriarCliente().PostarAsync("/api/ingredientes",
            new CriarIngredienteRequest(nomes.Agua.ToUpperInvariant(), UnidadeMedida.Grama));
        resposta.EnsureSuccessStatusCode();
        var carga = await EntrarAsync(Perfis.Admin);

        var erro = await Assert.ThrowsAsync<CargaInvalidaException>(
            () => carga.ExecutarAsync(Arquivo(nomes), simular: false, CancellationToken.None));

        Assert.Equal($"Ingrediente \"{nomes.Agua}\": já cadastrado em Grama, e o arquivo diz Mililitro.", Assert.Single(erro.Erros));
        Assert.Equal((0, 0), await ContarAsync(nomes)); // a água em maiúsculas tem outro nome no banco
    }

    [Fact]
    public async Task Quem_nao_e_admin_nao_carrega()
    {
        var nomes = NomesUnicos();
        var carga = await EntrarAsync(Perfis.Producao);

        var erro = await Assert.ThrowsAsync<ErroDaApiException>(
            () => carga.ExecutarAsync(Arquivo(nomes), simular: false, CancellationToken.None));

        Assert.StartsWith($"Criar o ingrediente \"{nomes.Agua}\": 403", erro.Message, StringComparison.Ordinal);
        Assert.Equal((0, 0), await ContarAsync(nomes));
    }

    public void Dispose()
    {
        foreach (var cliente in _clientes)
        {
            cliente.Dispose();
        }
    }
}
