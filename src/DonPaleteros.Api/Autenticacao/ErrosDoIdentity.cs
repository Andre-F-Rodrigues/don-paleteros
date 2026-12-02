using DonPaleteros.Domain.Comum;
using Microsoft.AspNetCore.Identity;

namespace DonPaleteros.Api.Autenticacao;

/// <summary>
/// Os erros do Identity vêm em inglês ("Passwords must be at least 10 characters"). Aqui viram as exceções do
/// app, com a mensagem do catálogo que a tela mostra (em espanhol ou português).
/// </summary>
internal static class ErrosDoIdentity
{
    public static void Garantir(IdentityResult resultado)
    {
        if (resultado.Succeeded)
        {
            return;
        }

        var codigos = resultado.Errors.Select(e => e.Code).ToHashSet(StringComparer.Ordinal);
        if (codigos.Contains(nameof(IdentityErrorDescriber.DuplicateEmail)) || codigos.Contains(nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            throw new RegraDeNegocioException(Chaves.UsuarioEmailRepetido);
        }

        if (codigos.Contains(nameof(IdentityErrorDescriber.InvalidEmail)) || codigos.Contains(nameof(IdentityErrorDescriber.InvalidUserName)))
        {
            throw new DadoInvalidoException(Chaves.EmailInvalido);
        }

        if (codigos.Contains(nameof(IdentityErrorDescriber.PasswordTooShort)))
        {
            throw new DadoInvalidoException(Chaves.SenhaCurta, ConfiguracaoDeAutenticacao.TamanhoMinimoDaSenha);
        }

        if (codigos.Contains(nameof(IdentityErrorDescriber.PasswordMismatch)))
        {
            throw new DadoInvalidoException(Chaves.SenhaAtualErrada);
        }

        // Qualquer outro é erro de programação ou de configuração: sai como 500, com os códigos no log.
        throw new InvalidOperationException("O Identity recusou a operação: " + string.Join(", ", codigos));
    }
}
