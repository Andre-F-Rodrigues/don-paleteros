using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.Producao;
using DonPaleteros.Domain.Receitas;

namespace DonPaleteros.Domain.Tests.Producao;

public class SaborProduzidoTests
{
    private static readonly DateOnly Hoje = new(2026, 10, 13);

    private static readonly DateTimeOffset Agora = new(2026, 10, 13, 9, 0, 0, TimeSpan.Zero);

    private static readonly string[] Limpeza = ["Mesas"];

    // Ids de ingrediente só para os testes.
    private const long Agua = 1;
    private const long LeiteEmPo = 2;
    private const long CocoRalado = 3;
    private const long Polpa = 4;
    private const long Acucar = 5;
    private const long LeiteCondensado = 6;
    private const long Palito = 90;
    private const long Embalagem = 91;

    private const string MotivoValido = "A pasteurizadora quebrou hoje de manhã";

    private static Receita Coco() => Receita.Criar("Coco", CategoriaReceita.Especiais, 30, pasteuriza: true,
        [ItemReceita.Criar(Agua, 2000), ItemReceita.Criar(LeiteEmPo, 250), ItemReceita.Criar(CocoRalado, 500)], Agora);

    // Maracuyá com leite condensado no recheio, sem pasteurizar: mede o pH.
    private static Receita Maracuya() => Receita.Criar("Maracuyá", CategoriaReceita.Recheadas, 25, pasteuriza: false,
        [ItemReceita.Criar(Polpa, 700), ItemReceita.Criar(Acucar, 150), ItemReceita.Criar(LeiteCondensado, 600, EtapaReceita.Recheio)], Agora);

    private static long _proximoLote = 100;

    private static LoteParaUso Lote(long ingrediente, string codigo = "L1", Validade? validade = null, bool esgotado = false, bool sugerido = true) =>
        new(Interlocked.Increment(ref _proximoLote), ingrediente, codigo, validade ?? Validade.NoMes(2027, 6), esgotado, sugerido);

    private static EscolhaDeLote Com(long ingrediente, LoteParaUso? lote = null) => new(ingrediente, ExigeLote: true, lote ?? Lote(ingrediente));

    private static EscolhaDeLote SemLote(long ingrediente) => new(ingrediente, ExigeLote: false, null);

    private static EscolhaDeLote[] LotesCoco() => [SemLote(Agua), Com(LeiteEmPo), Com(CocoRalado)];

    private static EscolhaDeLote[] LotesMaracuya() => [Com(Polpa), Com(Acucar), Com(LeiteCondensado)];

    private static DiaProducao Dia() => DiaProducao.Abrir(Hoje, [LeituraTemperatura.Criar("Cámara", -19)], [], Agora);

    // --- Iniciar ---

    [Fact]
    public void Iniciar_guarda_a_fotografia_da_versao_ativa_da_receita()
    {
        var dia = Dia();

        var sabor = dia.IniciarSabor(Coco(), 5, LotesCoco(), Agora);

        Assert.Equal(1, sabor.Numero);
        Assert.Equal("Coco", sabor.NomeReceita);
        Assert.Equal(1, sabor.VersaoReceita);
        Assert.True(sabor.Pasteuriza);
        Assert.Equal(150, sabor.RendimentoPrevisto);
        Assert.Equal(StatusSabor.EmAndamento, sabor.Status);
        Assert.Equal(StatusPasteurizacao.Pendente, sabor.Pasteurizacao);
        Assert.Equal(StatusPh.NaoSeAplica, sabor.StatusPh);
    }

    [Fact]
    public void Receita_que_nao_pasteuriza_pede_ph_e_nao_pasteurizacao()
    {
        var sabor = Dia().IniciarSabor(Maracuya(), 1, LotesMaracuya(), Agora);

        Assert.Equal(StatusPasteurizacao.NaoSeAplica, sabor.Pasteurizacao);
        Assert.Equal(StatusPh.Pendente, sabor.StatusPh);
    }

    [Fact]
    public void Mesmo_sabor_duas_vezes_no_dia_vira_duas_levas()
    {
        var dia = Dia();

        dia.IniciarSabor(Coco(), 5, LotesCoco(), Agora);
        var segunda = dia.IniciarSabor(Coco(), 3, LotesCoco(), Agora.AddHours(2));

        Assert.Equal(2, segunda.Numero);
        Assert.Equal(2, dia.Sabores.Count);
    }

    [Fact]
    public void Receita_desativada_nao_pode_ser_produzida()
    {
        var receita = Coco();
        receita.Desativar();

        Assert.Throws<RegraDeNegocioException>(() => Dia().IniciarSabor(receita, 1, LotesCoco(), Agora));
    }

    // --- Lotes ---

    [Fact]
    public void Guarda_codigo_e_validade_de_cada_lote_e_sem_lote_para_quem_nao_exige()
    {
        var leite = Lote(LeiteEmPo, "380797", Validade.EmData(new DateOnly(2027, 6, 2)));

        var sabor = Dia().IniciarSabor(Coco(), 1, [SemLote(Agua), Com(LeiteEmPo, leite), Com(CocoRalado)], Agora);

        var usado = sabor.Lotes.Single(l => l.IngredienteId == LeiteEmPo);
        Assert.Equal(leite.LoteId, usado.LoteMateriaPrimaId);
        Assert.Equal("380797", usado.Codigo);
        Assert.Equal("02/06/2027", usado.Validade);
        Assert.True(sabor.Lotes.Single(l => l.IngredienteId == Agua).SemLote);
    }

    [Fact]
    public void Ingrediente_que_nao_exige_lote_ainda_usa_um_se_houver()
    {
        // A menta às vezes vem com lote do Mercadona.
        var menta = Lote(Agua, "MERC-1");

        var sabor = Dia().IniciarSabor(Coco(), 1, [new EscolhaDeLote(Agua, ExigeLote: false, menta), Com(LeiteEmPo), Com(CocoRalado)], Agora);

        Assert.Equal("MERC-1", sabor.Lotes.Single(l => l.IngredienteId == Agua).Codigo);
    }

    [Fact]
    public void Faltar_o_lote_de_um_ingrediente_que_exige_lanca_excecao_dizendo_qual()
    {
        var erro = Assert.Throws<RegraDeNegocioException>(() =>
            Dia().IniciarSabor(Coco(), 1, [SemLote(Agua), new EscolhaDeLote(LeiteEmPo, ExigeLote: true, null), Com(CocoRalado)], Agora));

        Assert.Contains(LeiteEmPo.ToString(System.Globalization.CultureInfo.InvariantCulture), erro.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Ingrediente_da_receita_sem_escolha_nenhuma_lanca_excecao()
    {
        Assert.Throws<RegraDeNegocioException>(() => Dia().IniciarSabor(Coco(), 1, [SemLote(Agua), Com(LeiteEmPo)], Agora));
    }

    [Fact]
    public void Lote_de_ingrediente_que_nao_esta_na_receita_lanca_excecao()
    {
        Assert.Throws<DadoInvalidoException>(() =>
            Dia().IniciarSabor(Coco(), 1, [.. LotesCoco(), Com(Polpa)], Agora));
    }

    [Fact]
    public void Lote_de_outro_ingrediente_lanca_excecao()
    {
        var doCoco = Lote(CocoRalado);

        Assert.Throws<DadoInvalidoException>(() =>
            Dia().IniciarSabor(Coco(), 1, [SemLote(Agua), Com(LeiteEmPo, doCoco), Com(CocoRalado)], Agora));
    }

    [Fact]
    public void Lote_esgotado_lanca_excecao()
    {
        Assert.Throws<RegraDeNegocioException>(() =>
            Dia().IniciarSabor(Coco(), 1, [SemLote(Agua), Com(LeiteEmPo, Lote(LeiteEmPo, esgotado: true)), Com(CocoRalado)], Agora));
    }

    [Fact]
    public void Lote_vencido_no_dia_lanca_excecao_e_o_que_vence_no_dia_passa()
    {
        var vencido = Lote(LeiteEmPo, validade: Validade.EmData(Hoje.AddDays(-1)));
        var venceHoje = Lote(LeiteEmPo, validade: Validade.EmData(Hoje));

        Assert.Throws<RegraDeNegocioException>(() =>
            Dia().IniciarSabor(Coco(), 1, [SemLote(Agua), Com(LeiteEmPo, vencido), Com(CocoRalado)], Agora));
        Dia().IniciarSabor(Coco(), 1, [SemLote(Agua), Com(LeiteEmPo, venceHoje), Com(CocoRalado)], Agora);
    }

    [Fact]
    public void Usar_outro_lote_que_nao_o_sugerido_e_permitido_e_fica_anotado()
    {
        var naoSugerido = Lote(LeiteEmPo, sugerido: false);

        var sabor = Dia().IniciarSabor(Coco(), 1, [SemLote(Agua), Com(LeiteEmPo, naoSugerido), Com(CocoRalado)], Agora);

        Assert.True(sabor.Lotes.Single(l => l.IngredienteId == LeiteEmPo).ForaDaOrdemSugerida);
        Assert.False(sabor.Lotes.Single(l => l.IngredienteId == CocoRalado).ForaDaOrdemSugerida);
    }

    [Fact]
    public void Ingrediente_na_massa_e_no_recheio_recebe_um_lote_so()
    {
        var receita = Receita.Criar("Chocolate blanco", CategoriaReceita.Recheadas, 40, true,
            [ItemReceita.Criar(LeiteEmPo, 250), ItemReceita.Criar(LeiteEmPo, 100, EtapaReceita.Recheio)], Agora);

        var sabor = Dia().IniciarSabor(receita, 1, [Com(LeiteEmPo)], Agora);

        Assert.Single(sabor.Lotes);
    }

    // --- Pasteurização ---

    [Fact]
    public void Pasteurizacao_feita_libera_para_finalizar()
    {
        var dia = Dia();
        dia.IniciarSabor(Coco(), 5, LotesCoco(), Agora);

        dia.RegistrarPasteurizacao(1, feita: true);
        dia.FinalizarSabor(1, 198, Agora.AddHours(3));

        var sabor = dia.Sabores[0];
        Assert.Equal(StatusPasteurizacao.Feita, sabor.Pasteurizacao);
        Assert.Equal(198, sabor.QuantidadeProduzida);
        Assert.Equal(StatusSabor.Finalizado, sabor.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("quebrou")]
    [InlineData("   quebrou a máquina   ")] // 17 caracteres sem os espaços das pontas
    public void Sem_pasteurizar_exige_motivo_de_pelo_menos_20_caracteres(string? motivo)
    {
        var dia = Dia();
        dia.IniciarSabor(Coco(), 1, LotesCoco(), Agora);

        Assert.Throws<DadoInvalidoException>(() => dia.RegistrarPasteurizacao(1, feita: false, motivo));
        Assert.Equal(StatusPasteurizacao.Pendente, dia.Sabores[0].Pasteurizacao);
    }

    [Fact]
    public void Sem_pasteurizar_com_motivo_valido_fica_registrado()
    {
        var dia = Dia();
        dia.IniciarSabor(Coco(), 1, LotesCoco(), Agora);

        dia.RegistrarPasteurizacao(1, feita: false, $"  {MotivoValido}  ");

        Assert.Equal(StatusPasteurizacao.NaoFeita, dia.Sabores[0].Pasteurizacao);
        Assert.Equal(MotivoValido, dia.Sabores[0].MotivoSemPasteurizacao);
    }

    [Fact]
    public void Corrigir_para_feita_apaga_o_motivo()
    {
        var dia = Dia();
        dia.IniciarSabor(Coco(), 1, LotesCoco(), Agora);
        dia.RegistrarPasteurizacao(1, feita: false, MotivoValido);

        dia.RegistrarPasteurizacao(1, feita: true);

        Assert.Equal(StatusPasteurizacao.Feita, dia.Sabores[0].Pasteurizacao);
        Assert.Null(dia.Sabores[0].MotivoSemPasteurizacao);
    }

    [Fact]
    public void Pasteurizacao_numa_receita_que_nao_pasteuriza_lanca_excecao()
    {
        var dia = Dia();
        dia.IniciarSabor(Maracuya(), 1, LotesMaracuya(), Agora);

        Assert.Throws<RegraDeNegocioException>(() => dia.RegistrarPasteurizacao(1, feita: true));
    }

    // --- pH ---

    [Theory]
    [InlineData(4.1)] // o maracujá da folha do lote 247
    [InlineData(5.5)]
    public void Ph_ate_5_e_meio_dispensa_justificativa(double ph)
    {
        var dia = Dia();
        dia.IniciarSabor(Maracuya(), 1, LotesMaracuya(), Agora);

        dia.RegistrarPh(1, (decimal)ph);

        Assert.Equal(StatusPh.Medido, dia.Sabores[0].StatusPh);
        Assert.Equal((decimal)ph, dia.Sabores[0].Ph);
        Assert.Null(dia.Sabores[0].JustificativaPh);
    }

    [Fact]
    public void Ph_acima_de_5_e_meio_exige_justificativa()
    {
        var dia = Dia();
        dia.IniciarSabor(Maracuya(), 1, LotesMaracuya(), Agora);

        Assert.Throws<DadoInvalidoException>(() => dia.RegistrarPh(1, 5.6m));

        dia.RegistrarPh(1, 5.6m, "Polpa nova, refeito e conferido com o fornecedor");
        Assert.Equal(5.6m, dia.Sabores[0].Ph);
        Assert.NotNull(dia.Sabores[0].JustificativaPh);
    }

    [Fact]
    public void Ph_nao_medido_exige_justificativa()
    {
        var dia = Dia();
        dia.IniciarSabor(Maracuya(), 1, LotesMaracuya(), Agora);

        Assert.Throws<DadoInvalidoException>(() => dia.RegistrarPh(1, null));

        dia.RegistrarPh(1, null, "O medidor de pH estava sem bateria");
        Assert.Equal(StatusPh.NaoMedido, dia.Sabores[0].StatusPh);
        Assert.Null(dia.Sabores[0].Ph);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(14.1)]
    public void Ph_fora_da_escala_lanca_excecao(double ph)
    {
        var dia = Dia();
        dia.IniciarSabor(Maracuya(), 1, LotesMaracuya(), Agora);

        Assert.Throws<DadoInvalidoException>(() => dia.RegistrarPh(1, (decimal)ph));
    }

    [Fact]
    public void Ph_numa_receita_pasteurizada_lanca_excecao()
    {
        var dia = Dia();
        dia.IniciarSabor(Coco(), 1, LotesCoco(), Agora);

        Assert.Throws<RegraDeNegocioException>(() => dia.RegistrarPh(1, 4m));
    }

    // --- Finalizar e fechar ---

    [Fact]
    public void Finalizar_sem_pasteurizacao_registrada_diz_o_que_falta()
    {
        var dia = Dia();
        dia.IniciarSabor(Coco(), 1, LotesCoco(), Agora);

        var erro = Assert.Throws<RegraDeNegocioException>(() => dia.FinalizarSabor(1, 30, Agora));

        Assert.Contains("pasteurización", erro.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Finalizar_sem_ph_registrado_diz_o_que_falta()
    {
        var dia = Dia();
        dia.IniciarSabor(Maracuya(), 1, LotesMaracuya(), Agora);

        var erro = Assert.Throws<RegraDeNegocioException>(() => dia.FinalizarSabor(1, 25, Agora));

        Assert.Contains("pH", erro.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Finalizar_com_quantidade_zero_ou_negativa_lanca_excecao(int quantidade)
    {
        var dia = Dia();
        dia.IniciarSabor(Coco(), 1, LotesCoco(), Agora);
        dia.RegistrarPasteurizacao(1, true);

        Assert.Throws<DadoInvalidoException>(() => dia.FinalizarSabor(1, quantidade, Agora));
    }

    [Fact]
    public void Sabor_finalizado_nao_aceita_mais_registros()
    {
        var dia = Dia();
        dia.IniciarSabor(Coco(), 1, LotesCoco(), Agora);
        dia.RegistrarPasteurizacao(1, true);
        dia.FinalizarSabor(1, 30, Agora);

        Assert.Throws<RegraDeNegocioException>(() => dia.RegistrarPasteurizacao(1, false, MotivoValido));
        Assert.Throws<RegraDeNegocioException>(() => dia.FinalizarSabor(1, 41, Agora));
    }

    [Fact]
    public void Leva_que_nao_existe_lanca_excecao()
    {
        Assert.Throws<DadoInvalidoException>(() => Dia().RegistrarPasteurizacao(7, true));
    }

    [Fact]
    public void Dia_nao_fecha_com_sabor_em_andamento()
    {
        var dia = Dia();
        dia.IniciarSabor(Coco(), 1, LotesCoco(), Agora);

        var erro = Assert.Throws<RegraDeNegocioException>(() => dia.Fechar(Limpeza, Limpeza, Agora));

        Assert.Contains("Coco", erro.Message, StringComparison.Ordinal);
        Assert.Equal(StatusDiaProducao.Aberto, dia.Status);
    }

    [Fact]
    public void Dia_fechado_nao_aceita_sabor_novo()
    {
        var dia = Dia();
        dia.Fechar(Limpeza, Limpeza, Agora);

        Assert.Throws<RegraDeNegocioException>(() => dia.IniciarSabor(Coco(), 1, LotesCoco(), Agora));
    }

    // --- Materiais do dia ---

    [Fact]
    public void Abrir_anota_o_lote_em_uso_do_palito_e_da_embalagem()
    {
        var palito = Lote(Palito, "BSE 25-5337/035");
        var embalagem = Lote(Embalagem, "024073");

        var dia = DiaProducao.Abrir(Hoje, [LeituraTemperatura.Criar("Cámara", -19)], [palito, embalagem], Agora);

        Assert.Equal(["BSE 25-5337/035", "024073"], dia.Materiais.Select(m => m.Codigo));
    }

    [Fact]
    public void Material_com_lote_vencido_ou_repetido_lanca_excecao()
    {
        var vencido = Lote(Palito, validade: Validade.EmData(Hoje.AddDays(-1)));
        LeituraTemperatura[] temperatura = [LeituraTemperatura.Criar("Cámara", -19)];

        Assert.Throws<RegraDeNegocioException>(() => DiaProducao.Abrir(Hoje, temperatura, [vencido], Agora));
        Assert.Throws<DadoInvalidoException>(() => DiaProducao.Abrir(Hoje, temperatura, [Lote(Palito), Lote(Palito)], Agora));
    }
}
