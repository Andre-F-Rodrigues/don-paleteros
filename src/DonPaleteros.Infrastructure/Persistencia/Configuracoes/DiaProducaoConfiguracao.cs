using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Producao;
using DonPaleteros.Domain.Receitas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DonPaleteros.Infrastructure.Persistencia.Configuracoes;

internal sealed class DiaProducaoConfiguracao : IEntityTypeConfiguration<DiaProducao>
{
    public void Configure(EntityTypeBuilder<DiaProducao> builder)
    {
        builder.ToTable("dias_producao");

        // A data identifica o dia; o código do lote se repete todo ano.
        builder.HasIndex(d => d.Data).IsUnique();
        builder.HasIndex(d => d.CodigoLote);
        builder.Property(d => d.CodigoLote).HasMaxLength(16);
        builder.ComplexProperty(d => d.ValidadeProduto);
        builder.PrimitiveCollection(d => d.ItensLimpos);

        builder.OwnsMany(d => d.Temperaturas, leitura =>
        {
            leitura.ToTable("leituras_temperatura");
            leitura.Property(l => l.Equipamento).HasMaxLength(60);
            leitura.Property(l => l.Celsius).HasPrecision(5, 2);
        });

        builder.OwnsMany(d => d.Materiais, material =>
        {
            material.ToTable("materiais_dia_producao");
            ConfigurarLoteUsado(material);
        });

        builder.OwnsMany(d => d.Sabores, sabor =>
        {
            sabor.ToTable("sabores_produzidos");
            sabor.WithOwner().HasForeignKey("DiaProducaoId");
            sabor.HasKey("DiaProducaoId", nameof(SaborProduzido.Numero));
            sabor.Property(s => s.Numero).ValueGeneratedNever();
            sabor.Property(s => s.NomeReceita).HasMaxLength(120);
            sabor.Property(s => s.MotivoSemPasteurizacao).HasMaxLength(500);
            sabor.Property(s => s.JustificativaPh).HasMaxLength(500);
            sabor.Property(s => s.Ph).HasPrecision(4, 2);

            // O nome é copiado para o relatório, mas a receita tem que existir; o índice
            // (que a FK já cria) serve ao relatório de "quando fizemos Coco".
            sabor.HasOne<Receita>().WithMany().HasForeignKey(s => s.ReceitaId).OnDelete(DeleteBehavior.Restrict);

            sabor.OwnsMany(s => s.Lotes, lote =>
            {
                lote.ToTable("lotes_usados_sabor");
                ConfigurarLoteUsado(lote);

                // O caminho inverso do recall: "este lote de leite entrou em quais sabores?".
                lote.HasIndex(l => l.LoteMateriaPrimaId);
            });
        });
    }

    private static void ConfigurarLoteUsado<TDono>(OwnedNavigationBuilder<TDono, LoteUsado> lote)
        where TDono : class
    {
        lote.Property(l => l.Codigo).HasMaxLength(80);
        lote.Property(l => l.Validade).HasMaxLength(10);
        lote.Ignore(l => l.SemLote);
        lote.HasOne<Ingrediente>().WithMany().HasForeignKey(l => l.IngredienteId).OnDelete(DeleteBehavior.Restrict);
        lote.HasOne<LoteMateriaPrima>().WithMany().HasForeignKey(l => l.LoteMateriaPrimaId).OnDelete(DeleteBehavior.Restrict);
    }
}
