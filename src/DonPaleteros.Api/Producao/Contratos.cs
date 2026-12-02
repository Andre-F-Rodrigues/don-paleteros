using DonPaleteros.Api.MateriaPrima;
using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Producao;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Api.Producao;

public sealed record TemperaturaRequest(string Equipamento, decimal Celsius);

/// <param name="Data">Sem data, é hoje em Madrid.</param>
public sealed record AbrirDiaRequest(DateOnly? Data, IReadOnlyList<TemperaturaRequest>? Temperaturas);

public sealed record LoteEscolhidoRequest(long IngredienteId, long LoteId);

/// <param name="Lotes">Só os escolhidos: um ingrediente que não exige lote pode ficar de fora e entra "sem lote".</param>
public sealed record IniciarSaborRequest(long ReceitaId, int QuantidadeDeReceitas, IReadOnlyList<LoteEscolhidoRequest>? Lotes);

public sealed record RegistrarPasteurizacaoRequest(bool Feita, string? Motivo);

/// <param name="Ph">Nulo quando não foi medido; aí a justificativa é obrigatória.</param>
public sealed record RegistrarPhRequest(decimal? Ph, string? Justificativa);

public sealed record FinalizarSaborRequest(int QuantidadeProduzida);

public sealed record FecharDiaRequest(IReadOnlyList<string>? ItensLimpos);

/// <param name="PasteurizacaoPadrao">O tempo e a temperatura que a tela mostra no botão "Pasteurización hecha".</param>
public sealed record ConfiguracaoProducaoResponse(IReadOnlyList<string> Equipamentos, IReadOnlyList<string> Limpeza, string PasteurizacaoPadrao);

/// <param name="Dia">Nulo enquanto a produção de hoje não foi aberta.</param>
public sealed record HojeResponse(DateOnly Data, DiaProducaoResponse? Dia);

// --- O dia, como o relatório vai mostrar ---

public sealed record DiaProducaoResponse(
    long Id,
    DateOnly Data,
    string CodigoLote,
    string ValidadeProduto,
    StatusDiaProducao Status,
    DateTimeOffset AbertoEm,
    DateTimeOffset? FechadoEm,
    IReadOnlyList<TemperaturaRequest> Temperaturas,
    IReadOnlyList<LoteUsadoResponse> Materiais,
    IReadOnlyList<SaborProduzidoResponse> Sabores,
    IReadOnlyList<string> ItensLimpos,
    IReadOnlyList<string> Alertas);

public sealed record DiaProducaoResumoResponse(long Id, DateOnly Data, string CodigoLote, StatusDiaProducao Status, int Sabores);

public sealed record SaborProduzidoResponse(
    int Numero,
    long ReceitaId,
    string NomeReceita,
    int VersaoReceita,
    bool Pasteuriza,
    int QuantidadeDeReceitas,
    int RendimentoPrevisto,
    int? QuantidadeProduzida,
    StatusSabor Status,
    StatusPasteurizacao Pasteurizacao,
    string? MotivoSemPasteurizacao,
    StatusPh StatusPh,
    decimal? Ph,
    string? JustificativaPh,
    DateTimeOffset IniciadoEm,
    DateTimeOffset? FinalizadoEm,
    IReadOnlyList<LoteUsadoResponse> Lotes);

public sealed record LoteUsadoResponse(
    long IngredienteId,
    string Ingrediente,
    long? LoteMateriaPrimaId,
    string? Codigo,
    string? Validade,
    bool SemLote,
    bool ForaDaOrdemSugerida);

// --- O preparo: tudo o que a tela de iniciar um sabor precisa, numa chamada ---

public sealed record PreparoResponse(
    long ReceitaId,
    string Receita,
    int Versao,
    bool Pasteuriza,
    int QuantidadeDeReceitas,
    int RendimentoPrevisto,
    IReadOnlyList<PreparoItemResponse> Itens,
    IReadOnlyList<PreparoLotesResponse> Lotes);

public sealed record PreparoItemResponse(long IngredienteId, string Ingrediente, UnidadeMedida Unidade, EtapaReceita Etapa, decimal Quantidade);

/// <param name="LoteSugeridoId">O que vence primeiro; a tela já deixa marcado.</param>
public sealed record PreparoLotesResponse(
    long IngredienteId,
    string Ingrediente,
    bool ExigeLote,
    long? LoteSugeridoId,
    IReadOnlyList<LoteDisponivelResponse> Disponiveis);
