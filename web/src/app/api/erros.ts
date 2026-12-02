import { HttpErrorResponse } from '@angular/common/http';
import { textos } from '../idioma/idioma';

/**
 * A mensagem para mostrar na tela. A API responde em ProblemDetails, e o `detail` já diz o
 * que fazer ("Falta la temperatura de: Nevera."); o resto é rede ou erro inesperado.
 */
export function mensagemDeErro(erro: unknown): string {
  if (erro instanceof HttpErrorResponse) {
    const detalhe = (erro.error as { detail?: unknown } | null)?.detail;
    if (typeof detalhe === 'string' && detalhe.length > 0) {
      return detalhe;
    }

    if (erro.status === 0) {
      return textos().comum.semConexao;
    }
  }

  return textos().comum.erroInesperado;
}
