using DonPaleteros.Api.Comum;
using DonPaleteros.Api.MateriaPrima;
using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Producao;
using DonPaleteros.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DonPaleteros.Api.Producao;

public static class ProducaoEndpoints
{
    public static IEndpointRouteBuilder MapProducao(this IEndpointRouteBuilder app)
    {
        app.MapGet("/producao/configuracao", ObterConfiguracao).WithTags("Produção");
        app.MapGet("/producao/hoje", ObterHoje).WithTags("Produção");
        app.MapGet("/receitas/{id:long}/preparo", Preparar).WithTags("Produção");

        // O dia é identificado pela data (2026-10-13), que é única e é como a vigilância pergunta.
        var dias = app.MapGroup("/dias-producao").WithTags("Produção");
        dias.MapPost("/", AbrirDia);
        dias.MapGet("/", ListarDias);
        dias.MapGet("/{data}", ObterDia).WithName(nameof(ObterDia));
        dias.MapPost("/{data}/fechar", FecharDia);
        dias.MapPost("/{data}/sabores", IniciarSabor);
        dias.MapPost("/{data}/sabores/{numero:int}/pasteurizacao", RegistrarPasteurizacao);
        dias.MapPost("/{data}/sabores/{numero:int}/ph", RegistrarPh);
        dias.MapPost("/{data}/sabores/{numero:int}/finalizar", FinalizarSabor);
        return app;
    }

    private static IResult ObterConfiguracao(IOptions<ConfiguracaoProducao> configuracao) =>
        Results.Ok(new ConfiguracaoProducaoResponse(configuracao.Value.Equipamentos, configuracao.Value.Limpeza, configuracao.Value.PasteurizacaoPadrao));

    /// <summary>
    /// A tela inicial: que dia é hoje em Madrid, e o dia de produção, se já foi aberto. O "hoje" vem
    /// daqui, e não do relógio do tablet, para os dois nunca discordarem perto da meia-noite.
    /// </summary>
    private static async Task<IResult> ObterHoje(DonPaleterosDbContext db, Relogio relogio, CancellationToken ct)
    {
        var hoje = relogio.Hoje();
        var dia = await db.DiasProducao.AsNoTracking().SingleOrDefaultAsync(d => d.Data == hoje, ct);
        return Results.Ok(new HojeResponse(hoje, dia is null ? null : await DetalharAsync(dia, db, [], ct)));
    }

    // --- Preparo ---

    /// <summary>A calculadora mais os lotes de cada ingrediente, com o sugerido marcado, para a tela de iniciar um sabor.</summary>
    private static async Task<IResult> Preparar(long id, int receitas, DateOnly? data, DonPaleterosDbContext db, Relogio relogio, CancellationToken ct)
    {
        if (await db.Receitas.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, ct) is not { } receita)
        {
            return Respostas.NaoEncontrado(Chaves.ReceitaNaoExiste, id);
        }

        var versao = receita.VersaoAtiva;
        var plano = versao.Escalar(receitas);
        var ids = plano.Itens.Select(i => i.IngredienteId).Distinct().ToList();
        var ingredientes = await db.Ingredientes.AsNoTracking().Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        var lotes = await LotesDisponiveis.PorIngredienteAsync(db, ids, data ?? relogio.Hoje(), ct);

        return Results.Ok(new PreparoResponse(
            receita.Id, receita.Nome, versao.Numero, versao.Pasteuriza, plano.QuantidadeDeReceitas, plano.RendimentoPrevisto,
            plano.Itens.Select(i => new PreparoItemResponse(
                i.IngredienteId, ingredientes[i.IngredienteId].Nome, ingredientes[i.IngredienteId].Unidade, i.Etapa, i.Quantidade)).ToList(),
            ids.Select(ingredienteId => new PreparoLotesResponse(
                ingredienteId,
                ingredientes[ingredienteId].Nome,
                ingredientes[ingredienteId].ExigeLote,
                lotes[ingredienteId].FirstOrDefault()?.Lote.Id,
                lotes[ingredienteId].Select(LoteDisponivelResponse.De).ToList())).ToList()));
    }

    // --- Dia ---

    private static async Task<IResult> AbrirDia(
        AbrirDiaRequest request,
        DonPaleterosDbContext db,
        Relogio relogio,
        IOptions<ConfiguracaoProducao> configuracao,
        CancellationToken ct)
    {
        var data = request.Data ?? relogio.Hoje();
        if (await db.DiasProducao.AnyAsync(d => d.Data == data, ct))
        {
            return Respostas.Conflito(Chaves.DiaJaExiste, data);
        }

        var temperaturas = request.Temperaturas ?? [];
        var faltando = configuracao.Value.Equipamentos
            .Where(e => !temperaturas.Any(t => string.Equals(t.Equipamento?.Trim(), e, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        if (faltando.Count > 0)
        {
            return Respostas.ReferenciaInvalida(Chaves.FaltaTemperaturaDe, string.Join(", ", faltando));
        }

        // Palito e embalagem: o lote em uso é o que vence primeiro entre os que ainda não acabaram.
        var materiais = await db.Ingredientes.AsNoTracking().Where(i => i.Tipo == TipoIngrediente.MaterialDoDia).ToListAsync(ct);
        var lotes = await LotesDisponiveis.PorIngredienteAsync(db, materiais.Select(m => m.Id).ToList(), data, ct);
        var emUso = materiais
            .Select(m => lotes[m.Id].FirstOrDefault())
            .OfType<LoteCandidato>()
            .Select(c => ParaUso(c.Lote, c.IngredienteId, sugerido: true))
            .ToList();

        var dia = DiaProducao.Abrir(data, temperaturas.Select(t => LeituraTemperatura.Criar(t.Equipamento, t.Celsius)), emUso, relogio.Agora());
        db.DiasProducao.Add(dia);
        await db.SaveChangesAsync(ct);

        // Não trava a produção: o dia abre e a tela avisa o que falta cadastrar.
        var alertas = materiais
            .Where(m => !lotes[m.Id].Any())
            .Select(m => Respostas.Texto(Chaves.AlertaMaterialSemLote, m.Nome))
            .ToList();

        return Results.CreatedAtRoute(nameof(ObterDia), new { data = Rota(data) }, await DetalharAsync(dia, db, alertas, ct));
    }

    /// <summary>"Mostra o lote 247": o código se repete todo ano, então volta um dia por ano.</summary>
    private static async Task<IResult> ListarDias(string? lote, DonPaleterosDbContext db, CancellationToken ct)
    {
        var consulta = db.DiasProducao.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(lote))
        {
            var codigo = lote.Trim().ToUpperInvariant();
            consulta = consulta.Where(d => d.CodigoLote == codigo);
        }

        return Results.Ok(await consulta
            .OrderByDescending(d => d.Data)
            .Select(d => new DiaProducaoResumoResponse(d.Id, d.Data, d.CodigoLote, d.Status, d.Sabores.Count))
            .ToListAsync(ct));
    }

    private static async Task<IResult> ObterDia(DateOnly data, DonPaleterosDbContext db, CancellationToken ct) =>
        await db.DiasProducao.AsNoTracking().SingleOrDefaultAsync(d => d.Data == data, ct) is { } dia
            ? Results.Ok(await DetalharAsync(dia, db, [], ct))
            : DiaNaoEncontrado(data);

    private static async Task<IResult> FecharDia(
        DateOnly data,
        FecharDiaRequest request,
        DonPaleterosDbContext db,
        Relogio relogio,
        IOptions<ConfiguracaoProducao> configuracao,
        CancellationToken ct) =>
        await AlterarDiaAsync(data, db, ct, dia => dia.Fechar(request.ItensLimpos ?? [], [.. configuracao.Value.Limpeza], relogio.Agora()));

    // --- Sabores ---

    private static async Task<IResult> IniciarSabor(DateOnly data, IniciarSaborRequest request, DonPaleterosDbContext db, Relogio relogio, CancellationToken ct)
    {
        if (await db.DiasProducao.SingleOrDefaultAsync(d => d.Data == data, ct) is not { } dia)
        {
            return DiaNaoEncontrado(data);
        }

        if (await db.Receitas.SingleOrDefaultAsync(r => r.Id == request.ReceitaId, ct) is not { } receita)
        {
            return Respostas.ReferenciaInvalida(Chaves.ReceitaNaoExiste, request.ReceitaId);
        }

        var pedidos = request.Lotes ?? [];
        var idsDosLotes = pedidos.Select(p => p.LoteId).Distinct().ToList();
        var lotesPedidos = await (
            from lote in db.LotesMateriaPrima.AsNoTracking()
            join produto in db.Produtos on lote.ProdutoId equals produto.Id
            where idsDosLotes.Contains(lote.Id)
            select new { lote, produto.IngredienteId })
            .ToDictionaryAsync(x => x.lote.Id, ct);

        var inexistentes = idsDosLotes.Where(id => !lotesPedidos.ContainsKey(id)).ToList();
        if (inexistentes.Count > 0)
        {
            return Respostas.ReferenciaInvalida(Chaves.LotesInexistentes, string.Join(", ", inexistentes));
        }

        var daReceita = receita.VersaoAtiva.Itens.Select(i => i.IngredienteId).Distinct().ToList();
        var envolvidos = daReceita.Concat(pedidos.Select(p => p.IngredienteId)).Distinct().ToList();
        var exigeLote = await db.Ingredientes.Where(i => envolvidos.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => i.ExigeLote, ct);

        // "Fora da ordem" é calculado aqui, a partir do banco, e não confiado à tela.
        var sugeridos = await LotesDisponiveis.PorIngredienteAsync(db, envolvidos, dia.Data, ct);

        var escolhas = pedidos
            .Select(p =>
            {
                var escolhido = lotesPedidos[p.LoteId];
                var sugerido = sugeridos[p.IngredienteId].FirstOrDefault()?.Lote.Id == escolhido.lote.Id;
                return new EscolhaDeLote(p.IngredienteId, exigeLote.GetValueOrDefault(p.IngredienteId, true),
                    ParaUso(escolhido.lote, escolhido.IngredienteId, sugerido));
            })
            .Concat(daReceita
                .Where(id => pedidos.All(p => p.IngredienteId != id))
                .Select(id => new EscolhaDeLote(id, exigeLote.GetValueOrDefault(id, true), null)))
            .ToList();

        dia.IniciarSabor(receita, request.QuantidadeDeReceitas, escolhas, relogio.Agora());
        await db.SaveChangesAsync(ct);

        return Results.CreatedAtRoute(nameof(ObterDia), new { data = Rota(data) }, await DetalharAsync(dia, db, [], ct));
    }

    private static Task<IResult> RegistrarPasteurizacao(DateOnly data, int numero, RegistrarPasteurizacaoRequest request, DonPaleterosDbContext db, CancellationToken ct) =>
        AlterarSaborAsync(data, numero, db, ct, dia => dia.RegistrarPasteurizacao(numero, request.Feita, request.Motivo));

    private static Task<IResult> RegistrarPh(DateOnly data, int numero, RegistrarPhRequest request, DonPaleterosDbContext db, CancellationToken ct) =>
        AlterarSaborAsync(data, numero, db, ct, dia => dia.RegistrarPh(numero, request.Ph, request.Justificativa));

    private static Task<IResult> FinalizarSabor(DateOnly data, int numero, FinalizarSaborRequest request, DonPaleterosDbContext db, Relogio relogio, CancellationToken ct) =>
        AlterarSaborAsync(data, numero, db, ct, dia => dia.FinalizarSabor(numero, request.QuantidadeProduzida, relogio.Agora()));

    // --- Apoio ---

    private static async Task<IResult> AlterarSaborAsync(DateOnly data, int numero, DonPaleterosDbContext db, CancellationToken ct, Action<DiaProducao> alteracao) =>
        await AlterarDiaAsync(data, db, ct, alteracao, dia => dia.Sabores.Any(s => s.Numero == numero)
            ? null
            : Respostas.NaoEncontrado(Chaves.DiaSemTanda, data, numero));

    private static async Task<IResult> AlterarDiaAsync(
        DateOnly data,
        DonPaleterosDbContext db,
        CancellationToken ct,
        Action<DiaProducao> alteracao,
        Func<DiaProducao, IResult?>? conferir = null)
    {
        if (await db.DiasProducao.SingleOrDefaultAsync(d => d.Data == data, ct) is not { } dia)
        {
            return DiaNaoEncontrado(data);
        }

        if (conferir?.Invoke(dia) is { } erro)
        {
            return erro;
        }

        alteracao(dia);
        await db.SaveChangesAsync(ct);
        return Results.Ok(await DetalharAsync(dia, db, [], ct));
    }

    private static LoteParaUso ParaUso(LoteMateriaPrima lote, long ingredienteId, bool sugerido) =>
        new(lote.Id, ingredienteId, lote.Codigo, lote.Validade, lote.Esgotado, sugerido);

    private static string Rota(DateOnly data) => data.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static IResult DiaNaoEncontrado(DateOnly data) =>
        Respostas.NaoEncontrado(Chaves.SemDiaNaData, data);

    private static async Task<DiaProducaoResponse> DetalharAsync(DiaProducao dia, DonPaleterosDbContext db, IReadOnlyList<string> alertas, CancellationToken ct)
    {
        var ids = dia.Materiais.Concat(dia.Sabores.SelectMany(s => s.Lotes)).Select(l => l.IngredienteId).Distinct().ToList();
        var nomes = await db.Ingredientes.AsNoTracking().Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => i.Nome, ct);

        LoteUsadoResponse Lote(LoteUsado l) =>
            new(l.IngredienteId, nomes[l.IngredienteId], l.LoteMateriaPrimaId, l.Codigo, l.Validade, l.SemLote, l.ForaDaOrdemSugerida);

        return new DiaProducaoResponse(
            dia.Id, dia.Data, dia.CodigoLote, dia.ValidadeProduto.ToString(), dia.Status, dia.AbertoEm, dia.FechadoEm,
            dia.Temperaturas.Select(t => new TemperaturaRequest(t.Equipamento, t.Celsius)).ToList(),
            dia.Materiais.Select(Lote).ToList(),
            dia.Sabores.OrderBy(s => s.Numero).Select(s => new SaborProduzidoResponse(
                s.Numero, s.ReceitaId, s.NomeReceita, s.VersaoReceita, s.Pasteuriza, s.QuantidadeDeReceitas, s.RendimentoPrevisto,
                s.QuantidadeProduzida, s.Status, s.Pasteurizacao, s.MotivoSemPasteurizacao, s.StatusPh, s.Ph, s.JustificativaPh,
                s.IniciadoEm, s.FinalizadoEm, s.Lotes.Select(Lote).ToList())).ToList(),
            dia.ItensLimpos,
            alertas);
    }
}
