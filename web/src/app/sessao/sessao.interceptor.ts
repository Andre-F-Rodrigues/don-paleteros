import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { SessaoService } from './sessao.service';

/** O login e a checagem da sessão tratam o próprio 401; qualquer outro 401 é sessão que venceu. */
const tratamOProprio401 = ['/api/auth/login', '/api/auth/eu'];

export const sessaoInterceptor: HttpInterceptorFn = (requisicao, proximo) => {
  const sessao = inject(SessaoService);
  const router = inject(Router);

  return proximo(requisicao).pipe(
    catchError((erro: unknown) => {
      if (erro instanceof HttpErrorResponse && erro.status === 401 && !tratamOProprio401.includes(requisicao.url)) {
        sessao.esquecer();
        void router.navigate(['/entrar']);
      }

      return throwError(() => erro);
    }),
  );
};
