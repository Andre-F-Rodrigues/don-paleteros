import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { CriarUsuarioRequest, Perfil, Usuario } from '../api/modelos';

/** A gestão de usuários (só do admin) e a troca da própria senha (de todo mundo). */
@Injectable({ providedIn: 'root' })
export class UsuariosService {
  private readonly http = inject(HttpClient);

  listar(): Observable<Usuario[]> {
    return this.http.get<Usuario[]>('/api/usuarios');
  }

  criar(usuario: CriarUsuarioRequest): Observable<Usuario> {
    return this.http.post<Usuario>('/api/usuarios', usuario);
  }

  definirPerfil(id: number, perfil: Perfil): Observable<Usuario> {
    return this.http.put<Usuario>(`/api/usuarios/${id}/perfil`, { perfil });
  }

  desativar(id: number): Observable<Usuario> {
    return this.http.post<Usuario>(`/api/usuarios/${id}/desativar`, null);
  }

  reativar(id: number): Observable<Usuario> {
    return this.http.post<Usuario>(`/api/usuarios/${id}/reativar`, null);
  }

  /** A senha volta só nesta resposta: a tela mostra uma vez e não guarda. */
  gerarSenhaProvisoria(id: number): Observable<string> {
    return this.http.post<{ senha: string }>(`/api/usuarios/${id}/senha-provisoria`, null).pipe(map((r) => r.senha));
  }

  trocarMinhaSenha(senhaAtual: string, novaSenha: string): Observable<void> {
    return this.http.post<void>('/api/auth/senha', { senhaAtual, novaSenha });
  }
}
