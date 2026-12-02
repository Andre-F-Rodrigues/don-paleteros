using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DonPaleteros.Infrastructure.Persistencia;

/// <summary>
/// Como o <c>dotnet ef</c> cria o contexto (migrations e o bundle do deploy), sem subir a API: subir a API exige
/// a configuração de produção inteira, que não existe no build da imagem.
/// A connection string vem de <c>ConnectionStrings__DonPaleteros</c>, a mesma variável que a API lê no container;
/// sem ela, o Postgres local de desenvolvimento (o do docker-compose.yml da raiz, porta 5433).
/// </summary>
public sealed class DbContextDeDesign : IDesignTimeDbContextFactory<DonPaleterosDbContext>
{
    private const string BancoDeDesenvolvimento =
        "Host=localhost;Port=5433;Database=don_paleteros;Username=don_paleteros;Password=dev_local_only";

    public DonPaleterosDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DonPaleteros");
        var options = new DbContextOptionsBuilder<DonPaleterosDbContext>();
        ConfiguracaoDoBanco.Configurar(options, string.IsNullOrWhiteSpace(connectionString) ? BancoDeDesenvolvimento : connectionString);
        return new DonPaleterosDbContext(options.Options);
    }
}
