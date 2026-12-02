using DonPaleteros.Domain.Comum;
using DonPaleteros.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace DonPaleteros.Api.Comum;

/// <summary>
/// As regras vivem no domínio e avisam por exceção; aqui elas viram respostas HTTP em ProblemDetails, no idioma
/// da requisição (o RequestLocalization, antes deste tratador no pipeline, já leu o Accept-Language). O que não
/// estiver na lista segue como 500.
/// </summary>
internal sealed class TratadorDeErros(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        (int Status, Chave Titulo, Mensagem Detalhe)? resposta = exception switch
        {
            // JSON malformado, enum que não existe, parâmetro obrigatório faltando.
            BadHttpRequestException e => (e.StatusCode, Chaves.TituloDadosInvalidos, new Mensagem(Chaves.DadosIlegiveis)),
            DadoInvalidoException e => (StatusCodes.Status400BadRequest, Chaves.TituloDadosInvalidos, e.Mensagem),
            RegraDeNegocioException e => (StatusCodes.Status409Conflict, Chaves.TituloRegraDeNegocio, e.Mensagem),
            DbUpdateException e when ErrosDoBanco.ViolouUnicidade(e) =>
                (StatusCodes.Status409Conflict, Chaves.TituloRepetido, new Mensagem(Chaves.RegistroRepetido)),

            // Um ArgumentException do .NET vem em inglês, com "(Parameter 'nome')": é erro de
            // programação, e a tela não deve mostrá-lo como está.
            ArgumentException => (StatusCodes.Status400BadRequest, Chaves.TituloDadosInvalidos, new Mensagem(Chaves.DadosInvalidos)),
            _ => null,
        };

        if (resposta is not { } r)
        {
            return false;
        }

        httpContext.Response.StatusCode = r.Status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Status = r.Status, Title = Respostas.Texto(r.Titulo), Detail = r.Detalhe.NoIdiomaAtual() },
        });
    }
}
