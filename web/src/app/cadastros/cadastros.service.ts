import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { CriarLoteRequest, Fornecedor, Ingrediente, LoteDisponivel, Lote, Produto, TipoIngrediente, Unidade } from '../api/modelos';

/** Os cadastros da matéria-prima. A API decide quem pode o quê; a tela só esconde o que não dá. */
@Injectable({ providedIn: 'root' })
export class CadastrosService {
  private readonly http = inject(HttpClient);

  fornecedores(): Observable<Fornecedor[]> {
    return this.http.get<Fornecedor[]>('/api/fornecedores');
  }

  criarFornecedor(nome: string): Observable<Fornecedor> {
    return this.http.post<Fornecedor>('/api/fornecedores', { nome });
  }

  ingredientes(): Observable<Ingrediente[]> {
    return this.http.get<Ingrediente[]>('/api/ingredientes');
  }

  criarIngrediente(nome: string, unidade: Unidade, exigeLote: boolean, tipo: TipoIngrediente): Observable<Ingrediente> {
    return this.http.post<Ingrediente>('/api/ingredientes', { nome, unidade, exigeLote, tipo });
  }

  definirExigeLote(ingredienteId: number, exigeLote: boolean): Observable<Ingrediente> {
    return this.http.put<Ingrediente>(`/api/ingredientes/${ingredienteId}/exige-lote`, { exigeLote });
  }

  produtos(): Observable<Produto[]> {
    return this.http.get<Produto[]>('/api/produtos');
  }

  criarProduto(fornecedorId: number, ingredienteId: number, descricao: string): Observable<Produto> {
    return this.http.post<Produto>('/api/produtos', { fornecedorId, ingredienteId, descricao });
  }

  criarLote(requisicao: CriarLoteRequest): Observable<Lote> {
    return this.http.post<Lote>('/api/lotes-materia-prima', requisicao);
  }

  /** Os lotes que ainda existem, na ordem de uso: o primeiro é o que vence antes. */
  lotesDisponiveis(ingredienteId: number): Observable<LoteDisponivel[]> {
    return this.http.get<LoteDisponivel[]>(`/api/ingredientes/${ingredienteId}/lotes-disponiveis`);
  }

  esgotar(loteId: number): Observable<Lote> {
    return this.http.post<Lote>(`/api/lotes-materia-prima/${loteId}/esgotar`, null);
  }
}
