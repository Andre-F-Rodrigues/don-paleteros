using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Domain.Producao;

/// <summary>
/// Uma leva de um sabor no dia: qual versão da receita, quantas receitas, os lotes de cada
/// ingrediente, a pasteurização ou o pH, e quantas paletas saíram de verdade.
/// Só muda pelo <see cref="DiaProducao"/>, que é quem sabe se o dia ainda está aberto.
/// </summary>
public sealed class SaborProduzido
{
    /// <summary>O mínimo que a fábrica pediu para um motivo ou uma justificativa.</summary>
    public const int MinimoDeCaracteresNaJustificativa = 20;

    /// <summary>O limite do manual de elaboração deles.</summary>
    public const decimal PhMaximo = 5.5m;

    private readonly List<LoteUsado> _lotes = [];

    public int Numero { get; private set; }

    public long ReceitaId { get; private set; }

    public int VersaoReceita { get; private set; }

    /// <summary>Copiado da receita: o relatório não depende de a receita ainda existir com esse nome.</summary>
    public string NomeReceita { get; private set; } = null!;

    public bool Pasteuriza { get; private set; }

    public int QuantidadeDeReceitas { get; private set; }

    public int RendimentoPrevisto { get; private set; }

    public IReadOnlyList<LoteUsado> Lotes => _lotes;

    public StatusPasteurizacao Pasteurizacao { get; private set; }

    public string? MotivoSemPasteurizacao { get; private set; }

    public StatusPh StatusPh { get; private set; }

    public decimal? Ph { get; private set; }

    public string? JustificativaPh { get; private set; }

    public int? QuantidadeProduzida { get; private set; }

    public StatusSabor Status { get; private set; }

    public DateTimeOffset IniciadoEm { get; private set; }

    public DateTimeOffset? FinalizadoEm { get; private set; }

    private SaborProduzido()
    {
    }

    internal static SaborProduzido Iniciar(
        int numero,
        Receita receita,
        int quantidadeDeReceitas,
        IReadOnlyCollection<EscolhaDeLote> escolhas,
        DateOnly data,
        DateTimeOffset agora)
    {
        ArgumentNullException.ThrowIfNull(receita);
        ArgumentNullException.ThrowIfNull(escolhas);

        if (!receita.Ativa)
        {
            throw new RegraDeNegocioException(Chaves.ReceitaDesativada, receita.Nome);
        }

        var versao = receita.VersaoAtiva;
        var plano = versao.Escalar(quantidadeDeReceitas);

        var sabor = new SaborProduzido
        {
            Numero = numero,
            ReceitaId = receita.Id,
            VersaoReceita = versao.Numero,
            NomeReceita = receita.Nome,
            Pasteuriza = versao.Pasteuriza,
            QuantidadeDeReceitas = quantidadeDeReceitas,
            RendimentoPrevisto = plano.RendimentoPrevisto,
            Pasteurizacao = versao.Pasteuriza ? StatusPasteurizacao.Pendente : StatusPasteurizacao.NaoSeAplica,
            StatusPh = versao.Pasteuriza ? StatusPh.NaoSeAplica : StatusPh.Pendente,
            Status = StatusSabor.EmAndamento,
            IniciadoEm = agora,
        };
        sabor._lotes.AddRange(LotesDaReceita(versao, escolhas, data));
        return sabor;
    }

    /// <summary>Um lote por ingrediente da receita, nem mais nem menos; o mesmo vale para massa e recheio.</summary>
    private static List<LoteUsado> LotesDaReceita(VersaoReceita versao, IReadOnlyCollection<EscolhaDeLote> escolhas, DateOnly data)
    {
        if (escolhas.GroupBy(e => e.IngredienteId).Any(g => g.Count() > 1))
        {
            throw new DadoInvalidoException(Chaves.IngredienteComDoisLotes);
        }

        var daReceita = versao.Itens.Select(i => i.IngredienteId).Distinct().ToList();
        var porIngrediente = escolhas.ToDictionary(e => e.IngredienteId);

        var sobrando = porIngrediente.Keys.Except(daReceita).ToList();
        if (sobrando.Count > 0)
        {
            throw new DadoInvalidoException(Chaves.IngredientesForaDaReceita, string.Join(", ", sobrando));
        }

        var faltando = daReceita.Where(id => !porIngrediente.TryGetValue(id, out var e) || (e.ExigeLote && e.Lote is null)).ToList();
        if (faltando.Count > 0)
        {
            throw new RegraDeNegocioException(Chaves.FaltaEscolherLotes, string.Join(", ", faltando));
        }

        return daReceita.Select(id => LoteUsado.De(id, porIngrediente[id].Lote, data)).ToList();
    }

    internal void RegistrarPasteurizacao(bool feita, string? motivo)
    {
        GarantirEmAndamento();

        if (!Pasteuriza)
        {
            throw new RegraDeNegocioException(Chaves.ReceitaNaoPasteuriza, NomeReceita);
        }

        if (feita)
        {
            Pasteurizacao = StatusPasteurizacao.Feita;
            MotivoSemPasteurizacao = null;
            return;
        }

        MotivoSemPasteurizacao = Justificativa(motivo, new Mensagem(Chaves.SemPasteurizarSemMotivo, MinimoDeCaracteresNaJustificativa));
        Pasteurizacao = StatusPasteurizacao.NaoFeita;
    }

    /// <param name="ph">Nulo quando não foi medido; aí a justificativa é obrigatória.</param>
    internal void RegistrarPh(decimal? ph, string? justificativa)
    {
        GarantirEmAndamento();

        if (Pasteuriza)
        {
            throw new RegraDeNegocioException(Chaves.ReceitaPasteurizaSemPh, NomeReceita);
        }

        if (ph is not { } valor)
        {
            JustificativaPh = Justificativa(justificativa, new Mensagem(Chaves.PhNaoMedidoSemMotivo, MinimoDeCaracteresNaJustificativa));
            Ph = null;
            StatusPh = StatusPh.NaoMedido;
            return;
        }

        Exigir.Entre(valor, 0m, 14m, new Mensagem(Chaves.PhInvalido, valor));

        JustificativaPh = valor > PhMaximo
            ? Justificativa(justificativa, new Mensagem(Chaves.PhAcimaSemJustificativa, valor, PhMaximo, MinimoDeCaracteresNaJustificativa))
            : null;
        Ph = valor;
        StatusPh = StatusPh.Medido;
    }

    internal void Finalizar(int quantidadeProduzida, DateTimeOffset agora)
    {
        GarantirEmAndamento();
        Exigir.Positivo(quantidadeProduzida, Chaves.QuantidadeProduzidaInvalida);

        // Uma receita ou pasteuriza ou mede o pH (nunca os dois): no máximo uma das pendências existe.
        if (Pasteurizacao == StatusPasteurizacao.Pendente)
        {
            throw new RegraDeNegocioException(Chaves.FaltaPasteurizacaoParaTerminar, NomeReceita);
        }

        if (StatusPh == StatusPh.Pendente)
        {
            throw new RegraDeNegocioException(Chaves.FaltaPhParaTerminar, NomeReceita);
        }

        QuantidadeProduzida = quantidadeProduzida;
        Status = StatusSabor.Finalizado;
        FinalizadoEm = agora;
    }

    private void GarantirEmAndamento()
    {
        if (Status == StatusSabor.Finalizado)
        {
            throw new RegraDeNegocioException(Chaves.SaborJaTerminado, NomeReceita, Numero);
        }
    }

    /// <param name="mensagem">O que dizer se faltar: já com o mínimo de caracteres.</param>
    private static string Justificativa(string? texto, Mensagem mensagem)
    {
        var limpo = texto?.Trim() ?? string.Empty;
        if (limpo.Length < MinimoDeCaracteresNaJustificativa)
        {
            throw new DadoInvalidoException(mensagem);
        }

        return limpo;
    }
}

public enum StatusSabor
{
    EmAndamento,
    Finalizado,
}

public enum StatusPasteurizacao
{
    NaoSeAplica,
    Pendente,
    Feita,
    NaoFeita,
}

public enum StatusPh
{
    NaoSeAplica,
    Pendente,
    Medido,
    NaoMedido,
}
