using DonPaleteros.Domain.Comum;

namespace DonPaleteros.Domain.MateriaPrima;

public sealed class Fornecedor
{
    public long Id { get; private set; }

    public string Nome { get; private set; } = null!;

    private Fornecedor()
    {
    }

    public static Fornecedor Criar(string nome)
    {
        return new Fornecedor { Nome = Exigir.Texto(nome, Chaves.FaltaNomeFornecedor) };
    }
}
