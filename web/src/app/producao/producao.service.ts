import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AbrirDiaRequest,
  ConfiguracaoProducao,
  DiaProducao,
  DiaResumo,
  Hoje,
  IniciarSaborRequest,
  Preparo,
  ReceitaResumo,
} from '../api/modelos';

@Injectable({ providedIn: 'root' })
export class ProducaoService {
  private readonly http = inject(HttpClient);

  configuracao(): Observable<ConfiguracaoProducao> {
    return this.http.get<ConfiguracaoProducao>('/api/producao/configuracao');
  }

  /** O "hoje" vem da API, no fuso de Madrid, e não do relógio do tablet. */
  hoje(): Observable<Hoje> {
    return this.http.get<Hoje>('/api/producao/hoje');
  }

  abrirDia(requisicao: AbrirDiaRequest): Observable<DiaProducao> {
    return this.http.post<DiaProducao>('/api/dias-producao', requisicao);
  }

  /** Só os sabores ativos: os desativados não aparecem na produção. */
  receitas(): Observable<ReceitaResumo[]> {
    return this.http.get<ReceitaResumo[]>('/api/receitas');
  }

  /** A calculadora e os lotes de cada ingrediente, com o sugerido marcado, na data do dia. */
  preparo(receitaId: number, receitas: number, data: string): Observable<Preparo> {
    return this.http.get<Preparo>(`/api/receitas/${receitaId}/preparo`, { params: { receitas, data } });
  }

  iniciarSabor(data: string, requisicao: IniciarSaborRequest): Observable<DiaProducao> {
    return this.http.post<DiaProducao>(`/api/dias-producao/${data}/sabores`, requisicao);
  }

  registrarPasteurizacao(data: string, numero: number, feita: boolean, motivo?: string): Observable<DiaProducao> {
    return this.http.post<DiaProducao>(`/api/dias-producao/${data}/sabores/${numero}/pasteurizacao`, { feita, motivo });
  }

  /** `ph` nulo quando não foi medido; aí a justificativa é obrigatória. */
  registrarPh(data: string, numero: number, ph: number | null, justificativa?: string): Observable<DiaProducao> {
    return this.http.post<DiaProducao>(`/api/dias-producao/${data}/sabores/${numero}/ph`, { ph, justificativa });
  }

  finalizarSabor(data: string, numero: number, quantidadeProduzida: number): Observable<DiaProducao> {
    return this.http.post<DiaProducao>(`/api/dias-producao/${data}/sabores/${numero}/finalizar`, { quantidadeProduzida });
  }

  fecharDia(data: string, itensLimpos: string[]): Observable<DiaProducao> {
    return this.http.post<DiaProducao>(`/api/dias-producao/${data}/fechar`, { itensLimpos });
  }

  /** Todos os dias, do mais recente para o mais antigo; com `lote`, só os dias com esse código (um por ano). */
  listarDias(lote?: string): Observable<DiaResumo[]> {
    return this.http.get<DiaResumo[]>('/api/dias-producao', { params: lote ? { lote } : {} });
  }

  dia(data: string): Observable<DiaProducao> {
    return this.http.get<DiaProducao>(`/api/dias-producao/${data}`);
  }
}

/** Os links dos relatórios: na mesma origem da API, o cookie da sessão vai junto no download. */
export const relatorios = {
  pdf: (data: string) => `/api/dias-producao/${data}/relatorio.pdf`,
  excel: (data: string) => `/api/dias-producao/${data}/relatorio.xlsx`,
  periodo: (desde: string, hasta: string) =>
    `/api/relatorios/produccion.xlsx?desde=${encodeURIComponent(desde)}&hasta=${encodeURIComponent(hasta)}`,
};
