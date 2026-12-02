using DonPaleteros.Api.Autenticacao;
using DonPaleteros.Api.Comum;
using DonPaleteros.Domain.Comum;
using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace DonPaleteros.Api.MateriaPrima;

public static class MateriaPrimaEndpoints
{
    public static IEndpointRouteBuilder MapMateriaPrima(this IEndpointRouteBuilder app)
    {
        var fornecedores = app.MapGroup("/fornecedores").WithTags("Matéria-prima");
        fornecedores.MapPost("/", CriarFornecedor).RequireAuthorization(Politicas.Admin);
        fornecedores.MapGet("/", ListarFornecedores);
        fornecedores.MapGet("/{id:long}", ObterFornecedor).WithName(nameof(ObterFornecedor));

        var ingredientes = app.MapGroup("/ingredientes").WithTags("Matéria-prima");
        ingredientes.MapPost("/", CriarIngrediente).RequireAuthorization(Politicas.Admin);
        ingredientes.MapGet("/", ListarIngredientes);
        ingredientes.MapGet("/{id:long}", ObterIngrediente).WithName(nameof(ObterIngrediente));
        ingredientes.MapPut("/{id:long}/exige-lote", DefinirExigeLote).RequireAuthorization(Politicas.Admin);
        ingredientes.MapGet("/{id:long}/lotes-disponiveis", ListarLotesDisponiveis);

        var produtos = app.MapGroup("/produtos").WithTags("Matéria-prima");
        produtos.MapPost("/", CriarProduto).RequireAuthorization(Politicas.Admin);
        produtos.MapGet("/", ListarProdutos);
        produtos.MapGet("/{id:long}", ObterProduto).WithName(nameof(ObterProduto));

        var lotes = app.MapGroup("/lotes-materia-prima").WithTags("Matéria-prima");
        lotes.MapPost("/", CriarLote);
        lotes.MapGet("/{id:long}", ObterLote).WithName(nameof(ObterLote));
        lotes.MapPost("/{id:long}/esgotar", EsgotarLote);

        return app;
    }

    // --- Fornecedores ---

    private static async Task<IResult> CriarFornecedor(CriarFornecedorRequest request, DonPaleterosDbContext db, CancellationToken ct)
    {
        var fornecedor = Fornecedor.Criar(request.Nome);
        db.Fornecedores.Add(fornecedor);
        await db.SaveChangesAsync(ct);
        return Results.CreatedAtRoute(nameof(ObterFornecedor), new { id = fornecedor.Id }, FornecedorResponse.De(fornecedor));
    }

    private static async Task<IResult> ListarFornecedores(DonPaleterosDbContext db, CancellationToken ct) =>
        Results.Ok(await db.Fornecedores.AsNoTracking().OrderBy(f => f.Nome)
            .Select(f => new FornecedorResponse(f.Id, f.Nome)).ToListAsync(ct));

    private static async Task<IResult> ObterFornecedor(long id, DonPaleterosDbContext db, CancellationToken ct) =>
        await db.Fornecedores.AsNoTracking().SingleOrDefaultAsync(f => f.Id == id, ct) is { } fornecedor
            ? Results.Ok(FornecedorResponse.De(fornecedor))
            : Respostas.NaoEncontrado(Chaves.FornecedorNaoExiste, id);

    // --- Ingredientes ---

    private static async Task<IResult> CriarIngrediente(CriarIngredienteRequest request, DonPaleterosDbContext db, CancellationToken ct)
    {
        var ingrediente = Ingrediente.Criar(request.Nome, request.Unidade, request.ExigeLote, request.Tipo);
        db.Ingredientes.Add(ingrediente);
        await db.SaveChangesAsync(ct);
        return Results.CreatedAtRoute(nameof(ObterIngrediente), new { id = ingrediente.Id }, IngredienteResponse.De(ingrediente));
    }

    private static async Task<IResult> ListarIngredientes(DonPaleterosDbContext db, CancellationToken ct) =>
        Results.Ok(await db.Ingredientes.AsNoTracking().OrderBy(i => i.Nome)
            .Select(i => new IngredienteResponse(i.Id, i.Nome, i.Unidade, i.ExigeLote, i.Tipo)).ToListAsync(ct));

    private static async Task<IResult> DefinirExigeLote(long id, DefinirExigeLoteRequest request, DonPaleterosDbContext db, CancellationToken ct)
    {
        if (await db.Ingredientes.SingleOrDefaultAsync(i => i.Id == id, ct) is not { } ingrediente)
        {
            return Respostas.NaoEncontrado(Chaves.IngredienteNaoExiste, id);
        }

        ingrediente.DefinirExigeLote(request.ExigeLote);
        await db.SaveChangesAsync(ct);
        return Results.Ok(IngredienteResponse.De(ingrediente));
    }

    private static async Task<IResult> ObterIngrediente(long id, DonPaleterosDbContext db, CancellationToken ct) =>
        await db.Ingredientes.AsNoTracking().SingleOrDefaultAsync(i => i.Id == id, ct) is { } ingrediente
            ? Results.Ok(IngredienteResponse.De(ingrediente))
            : Respostas.NaoEncontrado(Chaves.IngredienteNaoExiste, id);

    /// <summary>Os lotes de todos os produtos deste ingrediente, na ordem em que devem ser usados.</summary>
    private static async Task<IResult> ListarLotesDisponiveis(long id, DonPaleterosDbContext db, Relogio relogio, CancellationToken ct)
    {
        if (!await db.Ingredientes.AnyAsync(i => i.Id == id, ct))
        {
            return Respostas.NaoEncontrado(Chaves.IngredienteNaoExiste, id);
        }

        var disponiveis = await LotesDisponiveis.PorIngredienteAsync(db, [id], relogio.Hoje(), ct);
        return Results.Ok(disponiveis[id].Select(LoteDisponivelResponse.De).ToList());
    }

    // --- Produtos ---

    private static async Task<IResult> CriarProduto(CriarProdutoRequest request, DonPaleterosDbContext db, CancellationToken ct)
    {
        if (!await db.Fornecedores.AnyAsync(f => f.Id == request.FornecedorId, ct))
        {
            return Respostas.ReferenciaInvalida(Chaves.FornecedorNaoExiste, request.FornecedorId);
        }

        if (!await db.Ingredientes.AnyAsync(i => i.Id == request.IngredienteId, ct))
        {
            return Respostas.ReferenciaInvalida(Chaves.IngredienteNaoExiste, request.IngredienteId);
        }

        var produto = Produto.Criar(request.FornecedorId, request.IngredienteId, request.Descricao);
        db.Produtos.Add(produto);
        await db.SaveChangesAsync(ct);
        return Results.CreatedAtRoute(nameof(ObterProduto), new { id = produto.Id }, ProdutoResponse.De(produto));
    }

    private static async Task<IResult> ListarProdutos(long? ingredienteId, DonPaleterosDbContext db, CancellationToken ct)
    {
        var consulta = db.Produtos.AsNoTracking();
        if (ingredienteId is long filtro)
        {
            consulta = consulta.Where(p => p.IngredienteId == filtro);
        }

        return Results.Ok(await consulta.OrderBy(p => p.Descricao)
            .Select(p => new ProdutoResponse(p.Id, p.FornecedorId, p.IngredienteId, p.Descricao)).ToListAsync(ct));
    }

    private static async Task<IResult> ObterProduto(long id, DonPaleterosDbContext db, CancellationToken ct) =>
        await db.Produtos.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct) is { } produto
            ? Results.Ok(ProdutoResponse.De(produto))
            : Respostas.NaoEncontrado(Chaves.ProdutoNaoExiste, id);

    // --- Lotes ---

    private static async Task<IResult> CriarLote(CriarLoteRequest request, DonPaleterosDbContext db, CancellationToken ct)
    {
        if (!await db.Produtos.AnyAsync(p => p.Id == request.ProdutoId, ct))
        {
            return Respostas.ReferenciaInvalida(Chaves.ProdutoNaoExiste, request.ProdutoId);
        }

        var lote = LoteMateriaPrima.Criar(request.ProdutoId, request.Codigo, ValidadeDto.ParaDominio(request.Validade), request.DataEntrada);
        db.LotesMateriaPrima.Add(lote);
        await db.SaveChangesAsync(ct);
        return Results.CreatedAtRoute(nameof(ObterLote), new { id = lote.Id }, LoteResponse.De(lote));
    }

    private static async Task<IResult> ObterLote(long id, DonPaleterosDbContext db, CancellationToken ct) =>
        await db.LotesMateriaPrima.AsNoTracking().SingleOrDefaultAsync(l => l.Id == id, ct) is { } lote
            ? Results.Ok(LoteResponse.De(lote))
            : Respostas.NaoEncontrado(Chaves.LoteNaoExiste, id);

    /// <summary>"Lote acabou": sem corpo, com a data de hoje em Madrid.</summary>
    private static async Task<IResult> EsgotarLote(long id, DonPaleterosDbContext db, Relogio relogio, CancellationToken ct)
    {
        if (await db.LotesMateriaPrima.SingleOrDefaultAsync(l => l.Id == id, ct) is not { } lote)
        {
            return Respostas.NaoEncontrado(Chaves.LoteNaoExiste, id);
        }

        lote.MarcarEsgotado(relogio.Hoje());
        await db.SaveChangesAsync(ct);
        return Results.Ok(LoteResponse.De(lote));
    }
}
