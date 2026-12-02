import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { CriarReceitaRequest, NovaVersaoRequest, ReceitaDetalhe, ReceitaResumo } from '../api/modelos';

/** O cadastro das receitas: só o admin, e a API confere. */
@Injectable({ providedIn: 'root' })
export class ReceitasService {
  private readonly http = inject(HttpClient);

  /** Com os desativados: o cadastro precisa ver todos, a produção só os ativos. */
  todas(): Observable<ReceitaResumo[]> {
    return this.http.get<ReceitaResumo[]>('/api/receitas', { params: { incluirInativas: true } });
  }

  receita(id: number): Observable<ReceitaDetalhe> {
    return this.http.get<ReceitaDetalhe>(`/api/receitas/${id}`);
  }

  criar(requisicao: CriarReceitaRequest): Observable<ReceitaDetalhe> {
    return this.http.post<ReceitaDetalhe>('/api/receitas', requisicao);
  }

  novaVersao(id: number, requisicao: NovaVersaoRequest): Observable<ReceitaDetalhe> {
    return this.http.post<ReceitaDetalhe>(`/api/receitas/${id}/versoes`, requisicao);
  }

  reativarVersao(id: number, numero: number): Observable<ReceitaDetalhe> {
    return this.http.post<ReceitaDetalhe>(`/api/receitas/${id}/versoes/${numero}/reativar`, null);
  }

  desativar(id: number): Observable<ReceitaDetalhe> {
    return this.http.post<ReceitaDetalhe>(`/api/receitas/${id}/desativar`, null);
  }

  reativar(id: number): Observable<ReceitaDetalhe> {
    return this.http.post<ReceitaDetalhe>(`/api/receitas/${id}/reativar`, null);
  }
}
