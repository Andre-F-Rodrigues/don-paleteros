using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;
using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.MateriaPrima;

namespace DonPaleteros.Domain.Tests.Comum;

/// <summary>
/// O catálogo de mensagens (Mensagens.resx, espanhol, e Mensagens.pt-BR.resx): toda chave nos dois, com os mesmos
/// {0}, {1}... Uma mensagem nova sem a tradução, ou com um valor a menos, falha aqui e não na tela.
/// </summary>
public partial class CatalogoDeMensagensTests
{
    private static readonly ResourceManager Catalogo =
        new("DonPaleteros.Domain.Comum.Mensagens", typeof(Mensagem).Assembly);

    private static readonly CultureInfo Portugues = CultureInfo.GetCultureInfo("pt-BR");

    private static Dictionary<string, string> Textos(CultureInfo cultura) =>
        Catalogo.GetResourceSet(cultura, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .ToDictionary(e => (string)e.Key, e => (string)e.Value!, StringComparer.Ordinal);

    private static HashSet<string> ChavesDoCodigo() =>
        typeof(Chaves).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(Chave))
            .Select(f => ((Chave)f.GetValue(null)!).Nome)
            .ToHashSet(StringComparer.Ordinal);

    [GeneratedRegex(@"\{(\d+)(?:[^}]*)\}")]
    private static partial Regex Lugar();

    private static string[] Lugares(string texto) =>
        Lugar().Matches(texto).Select(m => m.Groups[1].Value).Distinct().Order(StringComparer.Ordinal).ToArray();

    [Fact]
    public void Toda_chave_do_codigo_esta_nos_dois_catalogos_e_nada_sobra()
    {
        var espanhol = Textos(CultureInfo.InvariantCulture);
        var portugues = Textos(Portugues);
        var codigo = ChavesDoCodigo();

        Assert.Empty(codigo.Except(espanhol.Keys));
        Assert.Empty(codigo.Except(portugues.Keys));
        Assert.Empty(espanhol.Keys.Except(codigo));
        Assert.Empty(portugues.Keys.Except(codigo));
    }

    [Fact]
    public void Os_dois_idiomas_tem_os_mesmos_valores_em_cada_mensagem()
    {
        var espanhol = Textos(CultureInfo.InvariantCulture);
        var portugues = Textos(Portugues);

        var diferentes = espanhol
            .Where(e => !Lugares(e.Value).SequenceEqual(Lugares(portugues[e.Key])))
            .Select(e => e.Key)
            .ToList();

        Assert.Empty(diferentes);
        Assert.All(portugues.Values, texto => Assert.False(string.IsNullOrWhiteSpace(texto)));
    }

    [Fact]
    public void A_mensagem_sai_no_idioma_pedido_com_numero_e_data_dele()
    {
        var ph = new Mensagem(Chaves.PhAcimaSemJustificativa, 5.8m, 5.5m, 20);
        var dia = new Mensagem(Chaves.DiaJaFechado, new DateOnly(2026, 11, 12));

        Assert.Equal("El pH 5,8 supera 5,5: escriba la justificación, con al menos 20 caracteres.", ph.EmEspanhol());
        Assert.Equal("O pH 5,8 passa de 5,5: escreva a justificativa, com pelo menos 20 caracteres.", ph.Em(Portugues));
        Assert.Equal("O dia 12/11/2026 já está fechado.", dia.Em(Portugues));
    }

    [Fact]
    public void A_excecao_guarda_a_mensagem_e_o_Message_e_sempre_espanhol_mesmo_com_o_Windows_em_portugues()
    {
        var antes = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = Portugues;
        try
        {
            var erro = Assert.Throws<DadoInvalidoException>(() => Fornecedor.Criar(" "));

            Assert.Equal("Falta el nombre del proveedor.", erro.Message);
            Assert.Equal("Falta o nome do fornecedor.", erro.Mensagem.NoIdiomaAtual());
        }
        finally
        {
            CultureInfo.CurrentUICulture = antes;
        }
    }

    [Fact]
    public void Chave_que_nao_existe_no_catalogo_e_erro_de_programacao()
    {
        var erro = Assert.Throws<InvalidOperationException>(() => new Mensagem(new Chave("NaoExiste")).EmEspanhol());

        Assert.Contains("NaoExiste", erro.Message, StringComparison.Ordinal);
    }
}
