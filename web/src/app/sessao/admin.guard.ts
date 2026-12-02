import { computed, inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessaoService } from './sessao.service';

export const PERFIL_ADMIN = 'Admin';

/** Se quem está logado é admin. A API confere de novo: isto só decide o que a tela mostra. */
export function ehAdmin() {
  const sessao = inject(SessaoService);
  return computed(() => sessao.usuario()?.perfis.includes(PERFIL_ADMIN) ?? false);
}

/** As telas de "Gestión": quem não é admin volta para a produção de hoje. Roda depois do sessaoGuard. */
export const adminGuard: CanActivateFn = () => {
  const sessao = inject(SessaoService);
  return sessao.usuario()?.perfis.includes(PERFIL_ADMIN) ? true : inject(Router).createUrlTree(['/']);
};
