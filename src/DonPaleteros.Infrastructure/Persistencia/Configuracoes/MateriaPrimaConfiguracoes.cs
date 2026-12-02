using DonPaleteros.Domain.MateriaPrima;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DonPaleteros.Infrastructure.Persistencia.Configuracoes;

internal sealed class FornecedorConfiguracao : IEntityTypeConfiguration<Fornecedor>
{
    public void Configure(EntityTypeBuilder<Fornecedor> builder)
    {
        builder.ToTable("fornecedores");
        builder.Property(f => f.Nome).HasMaxLength(120);
        builder.HasIndex(f => f.Nome).IsUnique();
    }
}

internal sealed class IngredienteConfiguracao : IEntityTypeConfiguration<Ingrediente>
{
    public void Configure(EntityTypeBuilder<Ingrediente> builder)
    {
        builder.ToTable("ingredientes");
        builder.Property(i => i.Nome).HasMaxLength(120);
        builder.HasIndex(i => i.Nome).IsUnique();
    }
}

internal sealed class ProdutoConfiguracao : IEntityTypeConfiguration<Produto>
{
    public void Configure(EntityTypeBuilder<Produto> builder)
    {
        builder.ToTable("produtos");
        builder.Property(p => p.Descricao).HasMaxLength(200);
        builder.HasOne<Fornecedor>().WithMany().HasForeignKey(p => p.FornecedorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Ingrediente>().WithMany().HasForeignKey(p => p.IngredienteId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LoteMateriaPrimaConfiguracao : IEntityTypeConfiguration<LoteMateriaPrima>
{
    public void Configure(EntityTypeBuilder<LoteMateriaPrima> builder)
    {
        builder.ToTable("lotes_materia_prima");
        builder.Property(l => l.Codigo).HasMaxLength(80);
        builder.ComplexProperty(l => l.Validade);
        builder.HasOne<Produto>().WithMany().HasForeignKey(l => l.ProdutoId).OnDelete(DeleteBehavior.Restrict);

        // A busca da produção: lotes de um produto que ainda existem.
        builder.HasIndex(l => new { l.ProdutoId, l.EsgotadoEm });
    }
}
