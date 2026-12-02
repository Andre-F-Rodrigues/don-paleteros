using System.Globalization;
using System.Resources;

namespace DonPaleteros.Domain.Comum;

/// <summary>Uma chave do catálogo de mensagens. As que existem estão em <see cref="Chaves"/>.</summary>
public readonly record struct Chave(string Nome)
{
    public override string ToString() => Nome;
}

/// <summary>
/// Uma mensagem para a tela: a chave no catálogo (<see cref="Chaves"/>) e os valores dos {0}, {1}... O texto só é
/// montado na hora de mostrar, no idioma de quem pediu: espanhol (padrão) ou português do Brasil.
/// </summary>
public sealed class Mensagem
{
    private static readonly ResourceManager Catalogo =
        new("DonPaleteros.Domain.Comum.Mensagens", typeof(Mensagem).Assembly);

    /// <summary>O idioma da fábrica: das mensagens de exceção, dos logs e do relatório.</summary>
    public static readonly CultureInfo Espanhol = CultureInfo.GetCultureInfo("es-ES");

    public Mensagem(Chave chave, params object?[] valores)
    {
        Chave = chave;
        Valores = valores;
    }

    public Chave Chave { get; }

    public IReadOnlyList<object?> Valores { get; }

    /// <summary>
    /// O texto no idioma pedido; o que faltar no catálogo dele sai em espanhol. Números e datas também seguem o
    /// idioma ("5,8" nos dois).
    /// </summary>
    public string Em(CultureInfo cultura)
    {
        var modelo = Catalogo.GetString(Chave.Nome, cultura)
            ?? throw new InvalidOperationException($"A mensagem \"{Chave}\" não está no catálogo (Mensagens.resx).");
        return string.Format(cultura, modelo, [.. Valores]);
    }

    public string EmEspanhol() => Em(Espanhol);

    /// <summary>No idioma da requisição (o ASP.NET o põe em CurrentUICulture a partir do Accept-Language).</summary>
    public string NoIdiomaAtual() => Em(CultureInfo.CurrentUICulture);

    public override string ToString() => EmEspanhol();
}
