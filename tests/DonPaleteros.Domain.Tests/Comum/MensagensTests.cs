using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Producao;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Domain.Tests.Comum;

/// <summary>
/// As mensagens vão direto para a tela de quem produz: em espanhol, e sem o "(Parameter 'x')"
/// que o .NET acrescenta em inglês.
/// </summary>
public class MensagensTests
{
    private static readonly DateTimeOffset Agora = new(2026, 10, 13, 9, 0, 0, TimeSpan.Zero);

    public static TheoryData<string, Action> DadosDigitadosErrados => new()
    {
        { "Falta el nombre del proveedor.", () => Fornecedor.Criar("  ") },
        { "Falta el nombre del ingrediente.", () => Ingrediente.Criar("", UnidadeMedida.Grama) },
        { "Falta el código del lote.", () => LoteMateriaPrima.Criar(1, " ", Validade.NoMes(2027, 1), new DateOnly(2026, 10, 1)) },
        { "La fecha de caducidad 31/02/2027 no existe.", () => Validade.EmData(2027, 2, 31) },
        { "El mes de caducidad 13 no es válido.", () => Validade.NoMes(2027, 13) },
        { "La cantidad de cada ingrediente debe ser mayor que cero.", () => ItemReceita.Criar(1, 0) },
        { "La receta necesita al menos un ingrediente.", () => Receita.Criar("Coco", CategoriaReceita.Especiais, 30, true, [], Agora) },
    };

    [Theory]
    [MemberData(nameof(DadosDigitadosErrados))]
    public void Dado_digitado_errado_da_a_mensagem_em_espanhol(string esperado, Action acao)
    {
        var erro = Assert.Throws<DadoInvalidoException>(acao);

        Assert.Equal(esperado, erro.Message);
        Assert.DoesNotContain("Parameter", erro.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void O_pH_sai_com_virgula_como_na_tela()
    {
        var receita = Receita.Criar("Maracuyá", CategoriaReceita.Recheadas, 25, pasteuriza: false, [ItemReceita.Criar(1, 700)], Agora);
        var dia = DiaProducao.Abrir(new DateOnly(2026, 10, 13), [LeituraTemperatura.Criar("Cámara", -19)], [], Agora);
        dia.IniciarSabor(receita, 1, [new EscolhaDeLote(1, ExigeLote: false, null)], Agora);

        var erro = Assert.Throws<DadoInvalidoException>(() => dia.RegistrarPh(1, 5.8m, "curta"));

        Assert.Equal("El pH 5,8 supera 5,5: escriba la justificación, con al menos 20 caracteres.", erro.Message);
    }

    [Fact]
    public void Regra_do_negocio_tambem_sai_em_espanhol()
    {
        var dia = DiaProducao.Abrir(new DateOnly(2026, 10, 13), [LeituraTemperatura.Criar("Cámara", -19)], [], Agora);

        var erro = Assert.Throws<RegraDeNegocioException>(() => dia.Fechar(["Mesas"], ["Mesas", "Báscula"], Agora));

        Assert.Equal("Falta marcar la limpieza de: Báscula.", erro.Message);
    }
}
