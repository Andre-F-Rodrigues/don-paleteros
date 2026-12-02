import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, catchError, finalize, map, of, tap } from 'rxjs';
import { UsuarioLogado } from '../api/modelos';

/**
 * Quem está logado. A sessão mora num cookie HttpOnly que o JavaScript nem enxerga: aqui só se
 * guarda o que a API respondeu, para a tela saber o nome e os perfis.
 */
@Injectable({ providedIn: 'root' })
export class SessaoService {
  private readonly http = inject(HttpClient);

  readonly usuario = signal<UsuarioLogado | null>(null);

  /** Pergunta à API se o cookie ainda vale. Sem sessão, devolve nulo em vez de erro. */
  carregar(): Observable<UsuarioLogado | null> {
    return this.http.get<UsuarioLogado>('/api/auth/eu').pipe(
      tap((usuario) => this.usuario.set(usuario)),
      catchError(() => {
        this.usuario.set(null);
        return of(null);
      }),
    );
  }

  entrar(email: string, senha: string): Observable<UsuarioLogado> {
    return this.http
      .post<UsuarioLogado>('/api/auth/login', { email, senha })
      .pipe(tap((usuario) => this.usuario.set(usuario)));
  }

  sair(): Observable<void> {
    return this.http.post('/api/auth/logout', null).pipe(
      map(() => undefined),
      finalize(() => this.usuario.set(null)),
    );
  }

  /** O cookie venceu ou foi apagado: a tela volta ao login sem chamar a API. */
  esquecer(): void {
    this.usuario.set(null);
  }
}
