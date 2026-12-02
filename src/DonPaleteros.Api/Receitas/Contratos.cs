using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Api.Receitas;

public sealed record ItemReceitaRequest(long IngredienteId, decimal Quantidade, EtapaReceita Etapa = EtapaReceita.Massa);

public sealed record CriarReceitaRequest(
    string Nome,
    CategoriaReceita Categoria,
    int RendimentoPorReceita,
    bool Pasteuriza,
    IReadOnlyList<ItemReceitaRequest>? Itens);

public sealed record NovaVersaoRequest(
    int RendimentoPorReceita,
    bool Pasteuriza,
    IReadOnlyList<ItemReceitaRequest>? Itens,
    string? Motivo);

/// <summary>Uma linha da lista da produção: o sabor e o que a versão ativa diz.</summary>
public sealed record ReceitaResumoResponse(
    long Id,
    string Nome,
    CategoriaReceita Categoria,
    bool Ativa,
    int VersaoAtiva,
    int RendimentoPorReceita,
    bool Pasteuriza);

public sealed record ReceitaDetalheResponse(
    long Id,
    string Nome,
    CategoriaReceita Categoria,
    bool Ativa,
    IReadOnlyList<VersaoResponse> Versoes);

public sealed record VersaoResponse(
    int Numero,
    bool Ativa,
    int RendimentoPorReceita,
    bool Pasteuriza,
    DateTimeOffset CriadaEm,
    string? Motivo,
    IReadOnlyList<ItemResponse> Itens);

/// <summary>Um ingrediente com o nome e a unidade, para a tela não precisar de outra chamada.</summary>
public sealed record ItemResponse(long IngredienteId, string Ingrediente, UnidadeMedida Unidade, EtapaReceita Etapa, decimal Quantidade);

public sealed record CalculadoraResponse(
    long ReceitaId,
    string Receita,
    int Versao,
    bool Pasteuriza,
    int QuantidadeDeReceitas,
    int RendimentoPrevisto,
    IReadOnlyList<ItemResponse> Itens);
