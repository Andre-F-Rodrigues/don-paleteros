using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Receitas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DonPaleteros.Infrastructure.Persistencia.Configuracoes;

internal sealed class ReceitaConfiguracao : IEntityTypeConfiguration<Receita>
{
    public void Configure(EntityTypeBuilder<Receita> builder)
    {
        builder.ToTable("receitas");
        builder.Property(r => r.Nome).HasMaxLength(120);
        builder.HasIndex(r => r.Nome).IsUnique();
        builder.Ignore(r => r.VersaoAtiva);

        builder.OwnsMany(r => r.Versoes, versao =>
        {
            versao.ToTable("versoes_receita");
            versao.WithOwner().HasForeignKey("ReceitaId");
            versao.HasKey("ReceitaId", nameof(VersaoReceita.Numero));
            versao.Property(v => v.Numero).ValueGeneratedNever();
            versao.Property(v => v.Motivo).HasMaxLength(500);

            versao.OwnsMany(v => v.Itens, item =>
            {
                item.ToTable("itens_versao_receita");
                item.Property(i => i.Quantidade).HasPrecision(10, 3);
                item.HasOne<Ingrediente>().WithMany().HasForeignKey(i => i.IngredienteId).OnDelete(DeleteBehavior.Restrict);
            });
        });
    }
}
