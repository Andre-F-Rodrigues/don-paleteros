using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace DonPaleteros.Api.Comum;

/// <summary>Um lote que ainda pode ser usado, com o nome do produto e do fornecedor para a tela.</summary>
internal sealed record LoteCandidato(LoteMateriaPrima Lote, long IngredienteId, string Produto, string Fornecedor);

internal static class LotesDisponiveis
{
    /// <summary>
    /// Os lotes ainda usáveis de cada ingrediente, já na ordem de uso: o primeiro de cada grupo é o
    /// sugerido. A ordem é regra do domínio (validade só com mês vale até o fim do mês), então é feita
    /// em memória, e não no SQL.
    /// </summary>
    public static async Task<ILookup<long, LoteCandidato>> PorIngredienteAsync(
        DonPaleterosDbContext db,
        IReadOnlyCollection<long> ingredientes,
        DateOnly naData,
        CancellationToken ct)
    {
        var candidatos = await (
            from lote in db.LotesMateriaPrima.AsNoTracking()
            join produto in db.Produtos on lote.ProdutoId equals produto.Id
            join fornecedor in db.Fornecedores on produto.FornecedorId equals fornecedor.Id
            where ingredientes.Contains(produto.IngredienteId) && lote.EsgotadoEm == null
            select new LoteCandidato(lote, produto.IngredienteId, produto.Descricao, fornecedor.Nome))
            .ToListAsync(ct);

        return candidatos
            .GroupBy(c => c.IngredienteId)
            .SelectMany(grupo =>
            {
                var porLote = grupo.ToDictionary(c => c.Lote.Id);
                return OrdemDeUsoDeLotes.Ordenar(grupo.Select(c => c.Lote), naData).Select(l => porLote[l.Id]);
            })
            .ToLookup(c => c.IngredienteId);
    }
}
