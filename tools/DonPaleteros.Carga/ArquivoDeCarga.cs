using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Carga;

// O formato do arquivo, como vem do JSON: tudo opcional, para o LeitorDaCarga explicar o que falta.
// Campos a mais (_origem, _nota, duvidas) são para quem revisa o arquivo e ficam de fora.

public sealed record ArquivoDeCarga(IReadOnlyList<IngredienteDaCarga?>? Ingredientes, IReadOnlyList<ReceitaDaCarga?>? Receitas);

/// <param name="ExigeLote">Sem o campo, exige: é o caso de quase todo ingrediente.</param>
public sealed record IngredienteDaCarga(string? Nome, string? Unidade, bool ExigeLote = true);

/// <param name="Pasteuriza">Obrigatório: um "false" por esquecimento trocaria a pasteurização pelo pH.</param>
public sealed record ReceitaDaCarga(
    string? Nome,
    string? Categoria,
    int? RendimentoPorReceita,
    bool? Pasteuriza,
    IReadOnlyList<ItemDaCarga?>? Itens);

/// <param name="Etapa">Sem o campo, é a massa, como na API.</param>
public sealed record ItemDaCarga(string? Ingrediente, decimal? Quantidade, string? Etapa);

// O arquivo depois de validado: o que a carga manda para a API.

public sealed record CargaValidada(IReadOnlyList<NovoIngrediente> Ingredientes, IReadOnlyList<NovaReceita> Receitas);

public sealed record NovoIngrediente(string Nome, UnidadeMedida Unidade, bool ExigeLote);

public sealed record NovaReceita(
    string Nome,
    CategoriaReceita Categoria,
    int RendimentoPorReceita,
    bool Pasteuriza,
    IReadOnlyList<NovoItem> Itens);

public sealed record NovoItem(string Ingrediente, decimal Quantidade, EtapaReceita Etapa);

/// <summary>O arquivo tem erros: nada foi enviado para a API.</summary>
public sealed class CargaInvalidaException(IReadOnlyList<string> erros)
    : Exception("O arquivo de carga tem erros:" + Environment.NewLine + string.Join(Environment.NewLine, erros))
{
    public IReadOnlyList<string> Erros { get; } = erros;
}
