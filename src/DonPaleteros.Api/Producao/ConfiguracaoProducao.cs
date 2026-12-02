namespace DonPaleteros.Api.Producao;

/// <summary>
/// O que a produção pede todo dia, configurável sem mudar código (seção "Producao" do appsettings).
/// </summary>
public sealed class ConfiguracaoProducao
{
    public const string Secao = "Producao";

    /// <summary>Medidos ao abrir o dia. A fábrica usa a câmara, o arcón e a geladeira.</summary>
    public IReadOnlyList<string> Equipamentos { get; init; } = [];

    /// <summary>
    /// Marcados ao fechar o dia: os itens do formulário RIT-12-05-19 limpos a cada uso ou ao fim da
    /// jornada. Os semanais e mensais (paredes, ventanas, almacén) ficam fora.
    /// </summary>
    public IReadOnlyList<string> Limpeza { get; init; } = [];

    /// <summary>
    /// O app só registra "pasteurização feita", como a fábrica pediu; o relatório imprime o padrão
    /// de tempo e temperatura que o formulário pede ao lado.
    /// </summary>
    public string PasteurizacaoPadrao { get; init; } = "45 min, 85 °C";
}
