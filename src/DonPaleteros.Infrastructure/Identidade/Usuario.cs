using Microsoft.AspNetCore.Identity;

namespace DonPaleteros.Infrastructure.Identidade;

/// <summary>
/// Quem usa o app: o admin e as pessoas da produção. O domínio ainda não conhece usuários, por isso a
/// classe mora aqui. Ninguém é apagado: quem sai é desativado, e o nome continua nos registros antigos.
/// </summary>
public sealed class Usuario : IdentityUser<long>
{
    public const int TamanhoMaximoDoNome = 100;

    /// <summary>Como a pessoa aparece na tela ("Rosa"); o email é só para entrar.</summary>
    public string Nome { get; set; } = string.Empty;

    /// <summary>Desativado não entra, e quem estava logado sai na próxima conferência da sessão.</summary>
    public bool Ativo { get; set; } = true;
}

/// <summary>Os perfis do app, como nomes de papel do Identity. Cada usuário tem um só.</summary>
public static class Perfis
{
    /// <summary>Cadastra ingredientes, fornecedores, produtos, receitas e usuários. Pode tudo.</summary>
    public const string Admin = "Admin";

    /// <summary>Faz o dia: abre, registra os sabores, dá entrada em lotes e fecha.</summary>
    public const string Producao = "Producao";

    public static readonly IReadOnlyList<string> Todos = [Admin, Producao];
}
