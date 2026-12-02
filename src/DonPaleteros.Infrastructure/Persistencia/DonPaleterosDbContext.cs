using DonPaleteros.Domain.MateriaPrima;
using DonPaleteros.Domain.Producao;
using DonPaleteros.Domain.Receitas;
using DonPaleteros.Infrastructure.Identidade;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DonPaleteros.Infrastructure.Persistencia;

/// <summary>
/// Um banco só, com o domínio e os usuários: o backup é um, e uma produção pode apontar para
/// quem a registrou sem atravessar bancos.
/// </summary>
public sealed class DonPaleterosDbContext(DbContextOptions<DonPaleterosDbContext> options)
    : IdentityDbContext<Usuario, IdentityRole<long>, long>(options)
{
    public DbSet<Fornecedor> Fornecedores => Set<Fornecedor>();

    public DbSet<Ingrediente> Ingredientes => Set<Ingrediente>();

    public DbSet<Produto> Produtos => Set<Produto>();

    public DbSet<LoteMateriaPrima> LotesMateriaPrima => Set<LoteMateriaPrima>();

    public DbSet<Receita> Receitas => Set<Receita>();

    public DbSet<DiaProducao> DiasProducao => Set<DiaProducao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // O Identity primeiro: as configurações do domínio vêm depois e não são sobrescritas.
        base.OnModelCreating(modelBuilder);

        // Nomes em português, como o resto do banco, em vez de "AspNetUsers".
        modelBuilder.Entity<Usuario>(usuario =>
        {
            usuario.ToTable("usuarios");
            usuario.Property(u => u.Nome).HasMaxLength(Usuario.TamanhoMaximoDoNome);
            usuario.Property(u => u.Ativo).HasDefaultValue(true);
        });
        modelBuilder.Entity<IdentityRole<long>>().ToTable("perfis");
        modelBuilder.Entity<IdentityUserRole<long>>().ToTable("usuarios_perfis");
        modelBuilder.Entity<IdentityUserClaim<long>>().ToTable("usuarios_claims");
        modelBuilder.Entity<IdentityUserLogin<long>>().ToTable("usuarios_logins");
        modelBuilder.Entity<IdentityUserToken<long>>().ToTable("usuarios_tokens");
        modelBuilder.Entity<IdentityRoleClaim<long>>().ToTable("perfis_claims");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DonPaleterosDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Enums como texto: o banco fica legível para quem abrir uma consulta ou um backup.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(32);
    }
}
