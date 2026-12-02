using DonPaleteros.Api.Autenticacao;
using DonPaleteros.Api.Comum;
using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Receitas;
using DonPaleteros.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace DonPaleteros.Api.Receitas;

public static class ReceitasEndpoints
{
    public static IEndpointRouteBuilder MapReceitas(this IEndpointRouteBuilder app)
    {
        var receitas = app.MapGroup("/receitas").WithTags("Receitas");
        receitas.MapPost("/", CriarReceita).RequireAuthorization(Politicas.Admin);
        receitas.MapGet("/", ListarReceitas);
        receitas.MapGet("/{id:long}", ObterReceita).WithName(nameof(ObterReceita));
        receitas.MapPost("/{id:long}/versoes", CriarVersao).RequireAuthorization(Politicas.Admin);
        receitas.MapPost("/{id:long}/versoes/{numero:int}/reativar", ReativarVersao).RequireAuthorization(Politicas.Admin);
        receitas.MapPost("/{id:long}/desativar", DesativarReceita).RequireAuthorization(Politicas.Admin);
        receitas.MapPost("/{id:long}/reativar", ReativarReceita).RequireAuthorization(Politicas.Admin);
        receitas.MapGet("/{id:long}/calculadora", Calcular);
        return app;
    }

    private static async Task<IResult> CriarReceita(CriarReceitaRequest request, DonPaleterosDbContext db, Relogio relogio, CancellationToken ct)
    {
        if (await IngredientesQueFaltamAsync(request.Itens, db, ct) is { } erro)
        {
            return erro;
        }

        var receita = Receita.Criar(request.Nome, request.Categoria, request.RendimentoPorReceita, request.Pasteuriza,
            ParaDominio(request.Itens), relogio.Agora());
        db.Receitas.Add(receita);
        await db.SaveChangesAsync(ct);

        return Results.CreatedAtRoute(nameof(ObterReceita), new { id = receita.Id }, await DetalharAsync(receita, db, ct));
    }

    private static async Task<IResult> ListarReceitas(CategoriaReceita? categoria, bool? incluirInativas, DonPaleterosDbContext db, CancellationToken ct)
    {
        var consulta = db.Receitas.AsNoTracking();
        if (incluirInativas != true)
        {
            consulta = consulta.Where(r => r.Ativa);
        }

        if (categoria is { } filtro)
        {
            consulta = consulta.Where(r => r.Categoria == filtro);
        }

        var lista = await consulta.OrderBy(r => r.Nome).ToListAsync(ct);
        return Results.Ok(lista.Select(r => new ReceitaResumoResponse(
            r.Id, r.Nome, r.Categoria, r.Ativa, r.VersaoAtiva.Numero, r.VersaoAtiva.RendimentoPorReceita, r.VersaoAtiva.Pasteuriza)).ToList());
    }

    private static async Task<IResult> ObterReceita(long id, DonPaleterosDbContext db, CancellationToken ct) =>
        await db.Receitas.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, ct) is { } receita
            ? Results.Ok(await DetalharAsync(receita, db, ct))
            : NaoEncontrada(id);

    private static async Task<IResult> CriarVersao(long id, NovaVersaoRequest request, DonPaleterosDbContext db, Relogio relogio, CancellationToken ct)
    {
        if (await db.Receitas.SingleOrDefaultAsync(r => r.Id == id, ct) is not { } receita)
        {
            return NaoEncontrada(id);
        }

        if (await IngredientesQueFaltamAsync(request.Itens, db, ct) is { } erro)
        {
            return erro;
        }

        receita.NovaVersao(request.RendimentoPorReceita, request.Pasteuriza, ParaDominio(request.Itens), relogio.Agora(), request.Motivo);
        await db.SaveChangesAsync(ct);

        return Results.CreatedAtRoute(nameof(ObterReceita), new { id }, await DetalharAsync(receita, db, ct));
    }

    private static async Task<IResult> ReativarVersao(long id, int numero, DonPaleterosDbContext db, CancellationToken ct)
    {
        if (await db.Receitas.SingleOrDefaultAsync(r => r.Id == id, ct) is not { } receita)
        {
            return NaoEncontrada(id);
        }

        if (receita.Versoes.All(v => v.Numero != numero))
        {
            return Respostas.NaoEncontrado(Chaves.ReceitaSemVersao, receita.Nome, numero);
        }

        receita.ReativarVersao(numero);
        await db.SaveChangesAsync(ct);
        return Results.Ok(await DetalharAsync(receita, db, ct));
    }

    private static Task<IResult> DesativarReceita(long id, DonPaleterosDbContext db, CancellationToken ct) =>
        AlterarAsync(id, db, r => r.Desativar(), ct);

    private static Task<IResult> ReativarReceita(long id, DonPaleterosDbContext db, CancellationToken ct) =>
        AlterarAsync(id, db, r => r.Reativar(), ct);

    /// <summary>"Hoje vou fazer 5 receitas de coco": a versão ativa escalada, com nome e unidade de cada ingrediente.</summary>
    private static async Task<IResult> Calcular(long id, int receitas, DonPaleterosDbContext db, CancellationToken ct)
    {
        if (await db.Receitas.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, ct) is not { } receita)
        {
            return NaoEncontrada(id);
        }

        var versao = receita.VersaoAtiva;
        var plano = versao.Escalar(receitas);
        var ingredientes = await IngredientesPorIdAsync(plano.Itens.Select(i => i.IngredienteId), db, ct);

        return Results.Ok(new CalculadoraResponse(
            receita.Id, receita.Nome, versao.Numero, versao.Pasteuriza, plano.QuantidadeDeReceitas, plano.RendimentoPrevisto,
            plano.Itens.Select(i => Item(ingredientes[i.IngredienteId], i.Etapa, i.Quantidade)).ToList()));
    }

    // --- Apoio ---

    private static async Task<IResult> AlterarAsync(long id, DonPaleterosDbContext db, Action<Receita> alteracao, CancellationToken ct)
    {
        if (await db.Receitas.SingleOrDefaultAsync(r => r.Id == id, ct) is not { } receita)
        {
            return NaoEncontrada(id);
        }

        alteracao(receita);
        await db.SaveChangesAsync(ct);
        return Results.Ok(await DetalharAsync(receita, db, ct));
    }

    private static IResult NaoEncontrada(long id) => Respostas.NaoEncontrado(Chaves.ReceitaNaoExiste, id);

    private static IEnumerable<ItemReceita> ParaDominio(IReadOnlyList<ItemReceitaRequest>? itens)
    {
        _ = itens ?? throw new DadoInvalidoException(Chaves.ReceitaSemIngredientes);
        return itens.Select(i => ItemReceita.Criar(i.IngredienteId, i.Quantidade, i.Etapa));
    }

    /// <summary>Confere antes de gravar, para a resposta dizer quais ids estão errados em vez de estourar a FK.</summary>
    private static async Task<IResult?> IngredientesQueFaltamAsync(IReadOnlyList<ItemReceitaRequest>? itens, DonPaleterosDbContext db, CancellationToken ct)
    {
        if (itens is null)
        {
            return null; // o domínio recusa a lista ausente com 400.
        }

        var pedidos = itens.Select(i => i.IngredienteId).Distinct().ToList();
        var existentes = await db.Ingredientes.Where(i => pedidos.Contains(i.Id)).Select(i => i.Id).ToListAsync(ct);
        var faltando = pedidos.Except(existentes).ToList();

        return faltando.Count == 0
            ? null
            : Respostas.ReferenciaInvalida(Chaves.IngredientesInexistentes, string.Join(", ", faltando));
    }

    private static async Task<Dictionary<long, Ingrediente>> IngredientesPorIdAsync(IEnumerable<long> ids, DonPaleterosDbContext db, CancellationToken ct)
    {
        var lista = ids.Distinct().ToList();
        return await db.Ingredientes.AsNoTracking().Where(i => lista.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
    }

    private static async Task<ReceitaDetalheResponse> DetalharAsync(Receita receita, DonPaleterosDbContext db, CancellationToken ct)
    {
        var ingredientes = await IngredientesPorIdAsync(receita.Versoes.SelectMany(v => v.Itens).Select(i => i.IngredienteId), db, ct);

        return new ReceitaDetalheResponse(receita.Id, receita.Nome, receita.Categoria, receita.Ativa,
            receita.Versoes.OrderBy(v => v.Numero).Select(v => new VersaoResponse(
                v.Numero, v.Ativa, v.RendimentoPorReceita, v.Pasteuriza, v.CriadaEm, v.Motivo,
                v.Itens.Select(i => Item(ingredientes[i.IngredienteId], i.Etapa, i.Quantidade)).ToList())).ToList());
    }

    private static ItemResponse Item(Ingrediente ingrediente, EtapaReceita etapa, decimal quantidade) =>
        new(ingrediente.Id, ingrediente.Nome, ingrediente.Unidade, etapa, quantidade);
}
