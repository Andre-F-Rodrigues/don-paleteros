using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Carga.Tests;

// Arquivos inventados: as receitas reais ficam fora do Git, em dados-reais/.
public class LeitorDaCargaTests
{
    private const string Valido = """
        {
          "_origem": "um comentário para quem revisa",
          "ingredientes": [
            { "nome": "Agua", "unidade": "Mililitro", "exigeLote": false },
            { "nome": "Azúcar", "unidade": "Grama" },
            { "nome": "Fruta X", "unidade": "Grama" }
          ],
          "receitas": [
            {
              "nome": "Paleta X", "categoria": "Frutas", "rendimentoPorReceita": 30, "pasteuriza": false,
              "itens": [
                { "ingrediente": "Fruta X", "quantidade": 1500 },
                { "ingrediente": "agua", "quantidade": 1000.5, "etapa": "Massa" },
                { "ingrediente": "Azúcar", "quantidade": 250, "etapa": "Decoracao" }
              ],
              "duvidas": ["ignorada pela carga"],
              "_nota": "também"
            }
          ]
        }
        """;

    private static IReadOnlyList<string> Erros(string json) =>
        Assert.Throws<CargaInvalidaException>(() => LeitorDaCarga.Ler(json)).Erros;

    private static string ComReceita(string receita) => $$"""
        {
          "ingredientes": [ { "nome": "Agua", "unidade": "Mililitro" } ],
          "receitas": [ {{receita}} ]
        }
        """;

    [Fact]
    public void Le_o_arquivo_com_os_padroes_e_ignora_os_campos_de_revisao()
    {
        var carga = LeitorDaCarga.Ler(Valido);

        Assert.Equal(
            [
                new NovoIngrediente("Agua", UnidadeMedida.Mililitro, ExigeLote: false),
                new NovoIngrediente("Azúcar", UnidadeMedida.Grama, ExigeLote: true),
                new NovoIngrediente("Fruta X", UnidadeMedida.Grama, ExigeLote: true),
            ],
            carga.Ingredientes);

        var receita = Assert.Single(carga.Receitas);
        Assert.Equal(("Paleta X", CategoriaReceita.Frutas, 30, false),
            (receita.Nome, receita.Categoria, receita.RendimentoPorReceita, receita.Pasteuriza));
        Assert.Equal(
            [
                new NovoItem("Fruta X", 1500, EtapaReceita.Massa),
                new NovoItem("agua", 1000.5m, EtapaReceita.Massa),
                new NovoItem("Azúcar", 250, EtapaReceita.Decoracao),
            ],
            receita.Itens);
    }

    [Fact]
    public void Junta_todos_os_erros_de_uma_vez()
    {
        var erros = Erros("""
            {
              "ingredientes": [
                { "nome": "Agua", "unidade": "Litro" },
                { "nome": "agua", "unidade": "Mililitro" },
                { "unidade": "Grama" }
              ],
              "receitas": [
                {
                  "nome": "Paleta Y", "categoria": "Helados", "rendimentoPorReceita": 0,
                  "itens": [
                    { "ingrediente": "Leche", "quantidade": 100 },
                    { "ingrediente": "Agua", "quantidade": 0, "etapa": "Cobertura" }
                  ]
                }
              ]
            }
            """);

        Assert.Equal(
            [
                "Ingrediente \"Agua\": unidade \"Litro\" não existe (use Grama, Mililitro, Unidade).",
                "Ingrediente \"agua\": aparece mais de uma vez.",
                "Ingrediente 3: falta o nome.",
                "Receita \"Paleta Y\": categoria \"Helados\" não existe (use Frutas, Recheadas, Especiais, SemAcucar, Outros).",
                "Receita \"Paleta Y\": o rendimento por receita tem que ser maior que zero.",
                "Receita \"Paleta Y\": falta dizer se pasteuriza (true ou false).",
                "Receita \"Paleta Y\", \"Leche\": o ingrediente não está na lista de ingredientes do arquivo.",
                "Receita \"Paleta Y\", \"Agua\": a quantidade tem que ser maior que zero.",
                "Receita \"Paleta Y\", \"Agua\": etapa \"Cobertura\" não existe (use Massa, Recheio, Decoracao).",
            ],
            erros);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("grama")]
    [InlineData(" ")]
    public void A_unidade_tem_que_ser_o_nome_exato(string unidade)
    {
        var erro = Assert.Single(Erros($$"""{ "ingredientes": [ { "nome": "Sal", "unidade": "{{unidade}}" } ] }"""));

        Assert.StartsWith("Ingrediente \"Sal\": unidade", erro, StringComparison.Ordinal);
    }

    [Fact]
    public void Receita_repetida_sem_diferenciar_maiusculas_e_erro()
    {
        const string receita = """
            { "nome": "Coco", "categoria": "Especiais", "rendimentoPorReceita": 30, "pasteuriza": true,
              "itens": [ { "ingrediente": "Agua", "quantidade": 2000 } ] }
            """;

        var erro = Assert.Single(Erros(ComReceita(receita + "," + receita.Replace("Coco", "COCO", StringComparison.Ordinal))));

        Assert.Equal("Receita \"COCO\": aparece mais de uma vez.", erro);
    }

    [Fact]
    public void Receita_sem_ingredientes_e_erro()
    {
        var erro = Assert.Single(Erros(ComReceita("""
            { "nome": "Vazia", "categoria": "Outros", "rendimentoPorReceita": 10, "pasteuriza": true, "itens": [] }
            """)));

        Assert.Equal("Receita \"Vazia\": não tem ingredientes.", erro);
    }

    [Theory]
    [InlineData("{ \"ingredientes\": [ ")]
    [InlineData("""{ "receitas": [ { "nome": "X", "rendimentoPorReceita": 35.5 } ] }""")]
    public void Json_malformado_ou_com_tipo_errado_e_erro(string json)
    {
        var erro = Assert.Single(Erros(json));

        Assert.StartsWith("JSON inválido:", erro, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    public void Arquivo_vazio_e_erro(string json) => Assert.Single(Erros(json));
}
