using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Domain.Producao;

/// <summary>
/// Um dia de produção: abre com as temperaturas medidas, registra cada sabor feito e só fecha
/// com todos os sabores finalizados e a limpeza feita. É o que a vigilância pede para ver
/// por data ("mostra o 247").
/// </summary>
public sealed class DiaProducao
{
    private readonly List<LeituraTemperatura> _temperaturas = [];
    private readonly List<LoteUsado> _materiais = [];
    private readonly List<SaborProduzido> _sabores = [];

    public long Id { get; private set; }

    public DateOnly Data { get; private set; }

    public string CodigoLote { get; private set; } = null!;

    public Validade ValidadeProduto { get; private set; } = null!;

    public StatusDiaProducao Status { get; private set; }

    public DateTimeOffset AbertoEm { get; private set; }

    public DateTimeOffset? FechadoEm { get; private set; }

    public IReadOnlyList<LeituraTemperatura> Temperaturas => _temperaturas;

    /// <summary>Palito e embalagem: o lote em uso no dia, anotado ao abrir, sem ninguém digitar.</summary>
    public IReadOnlyList<LoteUsado> Materiais => _materiais;

    public IReadOnlyList<SaborProduzido> Sabores => _sabores;

    public string[] ItensLimpos { get; private set; } = [];

    private DiaProducao()
    {
    }

    /// <param name="materiais">O lote em uso de cada material do dia (palito, embalagem).</param>
    public static DiaProducao Abrir(
        DateOnly data,
        IEnumerable<LeituraTemperatura> temperaturas,
        IEnumerable<LoteParaUso> materiais,
        DateTimeOffset agora)
    {
        ArgumentNullException.ThrowIfNull(temperaturas);
        ArgumentNullException.ThrowIfNull(materiais);

        var leituras = temperaturas.ToList();
        if (leituras.Count == 0)
        {
            throw new RegraDeNegocioException(Chaves.DiaSemTemperaturas);
        }

        if (leituras.GroupBy(l => l.Equipamento, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1))
        {
            throw new DadoInvalidoException(Chaves.TemperaturaRepetida);
        }

        var lotesDeMaterial = materiais.ToList();
        if (lotesDeMaterial.GroupBy(m => m.IngredienteId).Any(g => g.Count() > 1))
        {
            throw new DadoInvalidoException(Chaves.MaterialRepetido);
        }

        var dia = new DiaProducao
        {
            Data = data,
            CodigoLote = CodigoDeLote.ParaData(data),
            ValidadeProduto = CodigoDeLote.ValidadeDoProduto(data),
            Status = StatusDiaProducao.Aberto,
            AbertoEm = agora,
        };
        dia._temperaturas.AddRange(leituras);
        dia._materiais.AddRange(lotesDeMaterial.Select(m => LoteUsado.De(m.IngredienteId, m, data)));
        return dia;
    }

    public SaborProduzido IniciarSabor(
        Receita receita,
        int quantidadeDeReceitas,
        IReadOnlyCollection<EscolhaDeLote> lotes,
        DateTimeOffset agora)
    {
        GarantirAberto();

        var sabor = SaborProduzido.Iniciar(_sabores.Count + 1, receita, quantidadeDeReceitas, lotes, Data, agora);
        _sabores.Add(sabor);
        return sabor;
    }

    public void RegistrarPasteurizacao(int sabor, bool feita, string? motivo = null)
    {
        GarantirAberto();
        Sabor(sabor).RegistrarPasteurizacao(feita, motivo);
    }

    public void RegistrarPh(int sabor, decimal? ph, string? justificativa = null)
    {
        GarantirAberto();
        Sabor(sabor).RegistrarPh(ph, justificativa);
    }

    public void FinalizarSabor(int sabor, int quantidadeProduzida, DateTimeOffset agora)
    {
        GarantirAberto();
        Sabor(sabor).Finalizar(quantidadeProduzida, agora);
    }

    /// <param name="itensLimpos">O que foi marcado como limpo no fim do dia.</param>
    /// <param name="itensExigidos">A lista de limpeza configurada: balança, mesas, pasteurizador...</param>
    public void Fechar(IEnumerable<string> itensLimpos, IReadOnlyCollection<string> itensExigidos, DateTimeOffset agora)
    {
        ArgumentNullException.ThrowIfNull(itensLimpos);
        ArgumentNullException.ThrowIfNull(itensExigidos);
        GarantirAberto();

        var emAndamento = _sabores.Where(s => s.Status == StatusSabor.EmAndamento).Select(s => s.NomeReceita).ToList();
        if (emAndamento.Count > 0)
        {
            throw new RegraDeNegocioException(Chaves.SaboresSemTerminar, string.Join(", ", emAndamento));
        }

        var limpos = itensLimpos
            .Where(i => !string.IsNullOrWhiteSpace(i))
            .Select(i => i.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var faltando = itensExigidos.Except(limpos, StringComparer.OrdinalIgnoreCase).ToList();
        if (faltando.Count > 0)
        {
            throw new RegraDeNegocioException(Chaves.FaltaLimpeza, string.Join(", ", faltando));
        }

        ItensLimpos = limpos;
        Status = StatusDiaProducao.Fechado;
        FechadoEm = agora;
    }

    private SaborProduzido Sabor(int numero) =>
        _sabores.SingleOrDefault(s => s.Numero == numero)
            ?? throw new DadoInvalidoException(Chaves.DiaSemTanda, Data, numero);

    private void GarantirAberto()
    {
        if (Status == StatusDiaProducao.Fechado)
        {
            throw new RegraDeNegocioException(Chaves.DiaJaFechado, Data);
        }
    }
}

public enum StatusDiaProducao
{
    Aberto,
    Fechado,
}
