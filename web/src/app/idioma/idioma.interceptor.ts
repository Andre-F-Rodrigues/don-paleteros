import { HttpInterceptorFn } from '@angular/common/http';
import { idioma } from './idioma';

/**
 * Cada chamada leva o idioma escolhido no aparelho. A API ainda responde as mensagens em espanhol; quando
 * tiver as de português, escolhe por este cabeçalho, sem mudar nada aqui.
 */
export const idiomaInterceptor: HttpInterceptorFn = (requisicao, proximo) =>
  proximo(
    requisicao.clone({ setHeaders: { 'Accept-Language': idioma() === 'pt-BR' ? 'pt-BR' : 'es' } }),
  );
