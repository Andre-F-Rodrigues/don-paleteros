import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { SessaoService } from './sessao.service';

/** Sem sessão, vai para o login. Ao abrir o app, pergunta à API se o cookie ainda vale. */
export const sessaoGuard: CanActivateFn = () => {
  const sessao = inject(SessaoService);
  const router = inject(Router);

  if (sessao.usuario()) {
    return true;
  }

  return sessao.carregar().pipe(map((usuario) => (usuario ? true : router.createUrlTree(['/entrar']))));
};
