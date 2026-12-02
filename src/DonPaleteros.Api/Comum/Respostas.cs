using DonPaleteros.Domain.Comum;

namespace DonPaleteros.Api.Comum;

/// <summary>
/// As respostas de erro da API, em ProblemDetails, com título e detalhe do catálogo de mensagens (<see cref="Chaves"/>)
/// no idioma da requisição: espanhol por padrão, português com Accept-Language: pt-BR.
/// </summary>
internal static class Respostas
{
    public static string Texto(Chave chave, params object?[] valores) => new Mensagem(chave, valores).NoIdiomaAtual();

    public static IResult NaoEncontrado(Chave chave, params object?[] valores) =>
        Problema(StatusCodes.Status404NotFound, Chaves.TituloNaoEncontrado, chave, valores);

    /// <summary>Um id no corpo da requisição que não existe é erro de quem enviou, não do recurso da rota.</summary>
    public static IResult ReferenciaInvalida(Chave chave, params object?[] valores) =>
        Problema(StatusCodes.Status400BadRequest, Chaves.TituloDadosInvalidos, chave, valores);

    public static IResult Conflito(Chave chave, params object?[] valores) =>
        Problema(StatusCodes.Status409Conflict, Chaves.TituloRegraDeNegocio, chave, valores);

    public static IResult NaoAutorizado(Chave tituloChave, Chave chave) =>
        Problema(StatusCodes.Status401Unauthorized, tituloChave, chave, []);

    private static IResult Problema(int status, Chave tituloChave, Chave chave, object?[] valores) =>
        Results.Problem(statusCode: status, title: Texto(tituloChave), detail: Texto(chave, valores));
}
