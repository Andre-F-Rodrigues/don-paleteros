using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.MateriaPrima;

namespace DonPaleteros.Api.MateriaPrima;

public sealed record CriarFornecedorRequest(string Nome);

public sealed record FornecedorResponse(long Id, string Nome)
{
    public static FornecedorResponse De(Fornecedor f) => new(f.Id, f.Nome);
}

/// <param name="ExigeLote">Desligue para o que às vezes vem sem lote: água, melancia do mercado, sal.</param>
/// <param name="Tipo"><c>MaterialDoDia</c> para palito e embalagem.</param>
public sealed record CriarIngredienteRequest(
    string Nome,
    UnidadeMedida Unidade,
    bool ExigeLote = true,
    TipoIngrediente Tipo = TipoIngrediente.Receita);

public sealed record DefinirExigeLoteRequest(bool ExigeLote);

public sealed record IngredienteResponse(long Id, string Nome, UnidadeMedida Unidade, bool ExigeLote, TipoIngrediente Tipo)
{
    public static IngredienteResponse De(Ingrediente i) => new(i.Id, i.Nome, i.Unidade, i.ExigeLote, i.Tipo);
}

public sealed record CriarProdutoRequest(long FornecedorId, long IngredienteId, string Descricao);

public sealed record ProdutoResponse(long Id, long FornecedorId, long IngredienteId, string Descricao)
{
    public static ProdutoResponse De(Produto p) => new(p.Id, p.FornecedorId, p.IngredienteId, p.Descricao);
}

/// <summary>Sem <c>Dia</c>, a validade é só mês e ano ("12/2026") e vale até o fim do mês.</summary>
public sealed record ValidadeDto(int Ano, int Mes, int? Dia)
{
    public static ValidadeDto De(Validade v) => new(v.Ano, v.Mes, v.Dia);

    public static Validade ParaDominio(ValidadeDto? dto)
    {
        _ = dto ?? throw new DadoInvalidoException(Chaves.FaltaValidadeLote);

        // 31/02 vira uma mensagem em espanhol, e não a exceção do DateOnly.
        return dto.Dia is int dia ? Validade.EmData(dto.Ano, dto.Mes, dia) : Validade.NoMes(dto.Ano, dto.Mes);
    }
}

public sealed record CriarLoteRequest(long ProdutoId, string Codigo, ValidadeDto? Validade, DateOnly DataEntrada);

public sealed record LoteResponse(
    long Id,
    long ProdutoId,
    string Codigo,
    ValidadeDto Validade,
    string ValidadeTexto,
    DateOnly DataEntrada,
    DateOnly? EsgotadoEm)
{
    public static LoteResponse De(LoteMateriaPrima l) =>
        new(l.Id, l.ProdutoId, l.Codigo, ValidadeDto.De(l.Validade), l.Validade.ToString(), l.DataEntrada, l.EsgotadoEm);
}

/// <summary>Um lote que ainda pode ser usado, com o que a tela da produção precisa mostrar.</summary>
public sealed record LoteDisponivelResponse(
    long Id,
    string Codigo,
    ValidadeDto Validade,
    string ValidadeTexto,
    DateOnly DataEntrada,
    long ProdutoId,
    string Produto,
    string Fornecedor)
{
    internal static LoteDisponivelResponse De(Comum.LoteCandidato c) => new(
        c.Lote.Id, c.Lote.Codigo, ValidadeDto.De(c.Lote.Validade), c.Lote.Validade.ToString(), c.Lote.DataEntrada,
        c.Lote.ProdutoId, c.Produto, c.Fornecedor);
}
