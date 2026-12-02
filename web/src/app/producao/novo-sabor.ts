import { DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Router, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { mensagemDeErro } from '../api/erros';
import { Preparo, ReceitaResumo } from '../api/modelos';
import { filtrar } from '../busca/filtrar';
import { locale, textos } from '../idioma/idioma';
import { ProducaoService } from './producao.service';
import { ORDEM_DAS_CATEGORIAS } from './textos';

const MAXIMO_DE_RECEITAS = 50;

/**
 * Começar um sabor, em dois passos. Primeiro, qual: botões grandes agrupados como na Carta, com busca (também em
 * português: "morango" → Fresa). Depois, quantas receitas, o que pesar e o lote de cada ingrediente, que já vem
 * marcado com o que vence primeiro. "Empezar" fica preso embaixo no celular.
 */
@Component({
  selector: 'app-novo-sabor',
  imports: [
    DecimalPipe,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
    RouterLink,
  ],
  template: `
    @let t = textos().nuevoSabor;
    @let comum = textos().comum;
    @if (carregando()) {
      <div class="centro"><mat-spinner diameter="48" [attr.aria-label]="comum.cargando" /></div>
    } @else if (erro(); as mensagem) {
      <p class="erro" role="alert">{{ mensagem }}</p>
      <a mat-stroked-button class="botao-grande" routerLink="/">{{ comum.volver }}</a>
    } @else if (escolhida(); as receita) {
      <header class="cabecalho">
        <div>
          <p class="chapeu">{{ t.titulo }}</p>
          <h1>{{ receita.nome }}</h1>
        </div>
        <button mat-stroked-button class="botao-grande" type="button" (click)="trocarReceita()">
          {{ t.cambiarSabor }}
        </button>
      </header>

      <section class="caixa">
        <h2>{{ t.cuantasRecetas }}</h2>
        <div class="quantidade">
          <button
            mat-stroked-button
            class="passo"
            type="button"
            [attr.aria-label]="t.unaMenos"
            [disabled]="quantidade() <= 1"
            (click)="mudarQuantidade(-1)"
          >
            −
          </button>
          <strong class="numero" data-testid="quantidade" aria-live="polite">{{
            quantidade()
          }}</strong>
          <button
            mat-stroked-button
            class="passo"
            type="button"
            [attr.aria-label]="t.unaMas"
            [disabled]="quantidade() >= maximoDeReceitas"
            (click)="mudarQuantidade(1)"
          >
            +
          </button>
        </div>
        @if (preparo(); as p) {
          <p class="previsto">
            {{ t.previsto }}
            <strong class="numero" data-testid="previsto">{{ p.rendimentoPrevisto }}</strong>
            {{ t.paletas }}
            @if (p.pasteuriza) {
              · {{ comum.sePasteuriza }}
            }
          </p>
        }
      </section>

      @if (preparo(); as p) {
        <section class="caixa">
          <h2>{{ t.quePesar }}</h2>
          <table class="pesar">
            <tbody>
              @for (item of p.itens; track item.ingredienteId + item.etapa) {
                <tr>
                  <td>
                    {{ item.ingrediente }}
                    @if (item.etapa === 'Recheio') {
                      <span class="etapa">{{ t.relleno }}</span>
                    }
                    @if (item.etapa === 'Decoracao') {
                      <span class="etapa">{{ t.decoracion }}</span>
                    }
                  </td>
                  <td class="numero quanto">
                    {{ item.quantidade | number: '1.0-3' : locale() }}
                    {{ comum.simbolos[item.unidade] }}
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </section>

        <section class="caixa">
          <h2>{{ t.lotes }}</h2>
          <p class="suave">{{ t.lotesExplicacao }}</p>
          @for (grupo of p.lotes; track grupo.ingredienteId) {
            <fieldset class="lote" [attr.data-testid]="'lotes-' + grupo.ingredienteId">
              <legend>{{ grupo.ingrediente }}</legend>
              @if (grupo.exigeLote && grupo.disponiveis.length === 0) {
                <p class="erro" role="alert">{{ t.semLotes(grupo.ingrediente) }}</p>
              } @else {
                <div
                  class="opcoes"
                  role="radiogroup"
                  [attr.aria-label]="t.loteDe(grupo.ingrediente)"
                >
                  @for (lote of grupo.disponiveis; track lote.id) {
                    <label
                      class="opcao"
                      [class.marcada]="escolhas()[grupo.ingredienteId] === lote.id"
                    >
                      <input
                        type="radio"
                        [name]="'lote-' + grupo.ingredienteId"
                        [checked]="escolhas()[grupo.ingredienteId] === lote.id"
                        (change)="escolherLote(grupo.ingredienteId, lote.id)"
                      />
                      <span class="texto">
                        <strong class="numero">{{ lote.codigo }}</strong>
                        <span class="suave"
                          >{{ comum.caducidadeCurta(lote.validadeTexto) }} ·
                          {{ lote.produto }}</span
                        >
                      </span>
                      @if (lote.id === grupo.loteSugeridoId) {
                        <span class="sugerido">{{ t.caducaAntes }}</span>
                      }
                    </label>
                  }
                  @if (!grupo.exigeLote) {
                    <label class="opcao" [class.marcada]="escolhas()[grupo.ingredienteId] === null">
                      <input
                        type="radio"
                        [name]="'lote-' + grupo.ingredienteId"
                        [checked]="escolhas()[grupo.ingredienteId] === null"
                        (change)="escolherLote(grupo.ingredienteId, null)"
                      />
                      <span class="texto">{{ t.semLote }}</span>
                    </label>
                  }
                </div>
              }
            </fieldset>
          }
        </section>

        <div class="barra-de-acao">
          @if (erroAoIniciar(); as mensagem) {
            <p class="erro" role="alert">{{ mensagem }}</p>
          }
          <button
            mat-flat-button
            class="botao-grande largo"
            type="button"
            [disabled]="!podeComecar()"
            (click)="comecar()"
          >
            {{ iniciando() ? t.empezando : t.empezar }}
          </button>
        </div>
      } @else {
        <div class="centro"><mat-spinner diameter="40" [attr.aria-label]="comum.cargando" /></div>
      }
    } @else {
      <header>
        <p class="chapeu">{{ t.titulo }}</p>
        <h1>{{ t.pregunta }}</h1>
      </header>

      @if (receitas().length === 0) {
        <p>{{ t.semSabores }}</p>
      } @else {
        <mat-form-field appearance="outline" class="busca">
          <mat-label>{{ t.buscarSabor }}</mat-label>
          <input
            matInput
            type="search"
            autocomplete="off"
            [attr.aria-label]="t.buscarSabor"
            [placeholder]="comum.busca.digite"
            [value]="busca()"
            (input)="busca.set($any($event.target).value)"
          />
        </mat-form-field>
      }

      @for (grupo of grupos(); track grupo.categoria) {
        <h2>{{ grupo.categoria }}</h2>
        <div class="receitas">
          @for (receita of grupo.receitas; track receita.id) {
            <button class="receita" type="button" (click)="escolher(receita)">
              {{ receita.nome }}
            </button>
          }
        </div>
      } @empty {
        @if (busca().trim()) {
          <p class="suave" role="status">{{ t.nenhumSaborPara(busca()) }}</p>
        }
      }
      <a mat-stroked-button class="botao-grande voltar" routerLink="/">{{ comum.volver }}</a>
    }
  `,
  styles: `
    :host {
      display: block;
      max-width: 760px;
    }
    .centro {
      display: grid;
      place-items: center;
      padding: 32px;
    }
    h1 {
      font-size: 1.75rem;
      margin: 0;
    }
    h2 {
      font-size: 1.25rem;
      margin: 0 0 12px;
    }
    header {
      margin-bottom: 16px;
    }
    .cabecalho {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-end;
      justify-content: space-between;
      gap: 12px;
    }
    .suave {
      margin: 0 0 12px;
      color: var(--dp-texto-suave);
    }
    .caixa {
      margin-top: 16px;
      padding: 16px 20px;
      border: 1.5px solid var(--dp-borda);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
    }

    /* Passo 1: qual sabor. */
    .busca {
      width: 100%;
    }
    .receitas + h2,
    .busca + h2 {
      margin-top: 8px;
    }
    .receitas {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(min(100%, 220px), 1fr));
      gap: 12px;
      margin-bottom: 20px;
    }
    .receita {
      min-height: 72px;
      padding: 12px 16px;
      border: 2px solid var(--dp-verde);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
      color: var(--dp-verde);
      font: inherit;
      font-size: 1.2rem;
      font-weight: 700;
      text-align: left;
      cursor: pointer;
    }
    .receita:hover {
      background: var(--dp-verde-claro);
    }
    .voltar {
      margin-top: 8px;
    }

    /* Passo 2: quantas, o que pesar, os lotes. */
    .quantidade {
      display: flex;
      align-items: center;
      gap: 20px;
    }
    .quantidade strong {
      font-size: 2.5rem;
      min-width: 2ch;
      text-align: center;
    }
    .passo.mat-mdc-button-base {
      min-width: 72px;
      min-height: 64px;
      font-size: 2rem;
    }
    .previsto {
      font-size: 1.2rem;
      margin: 12px 0 0;
    }
    .pesar {
      width: 100%;
      border-collapse: collapse;
      font-size: 1.15rem;
    }
    .pesar td {
      padding: 10px 4px;
      border-bottom: 1px solid var(--dp-verde-claro);
    }
    .pesar tr:last-child td {
      border-bottom: 0;
    }
    .quanto {
      text-align: right;
      white-space: nowrap;
      font-size: 1.25rem;
    }
    .etapa {
      color: var(--dp-texto-suave);
      font-size: 0.95rem;
    }
    .lote {
      margin: 0 0 16px;
      padding: 0;
      border: 0;
    }
    .lote:last-child {
      margin-bottom: 0;
    }
    legend {
      padding: 0;
      margin-bottom: 8px;
      font-weight: 700;
      font-size: 1.15rem;
    }
    .opcoes {
      display: grid;
      gap: 8px;
    }
    .opcao {
      display: flex;
      align-items: center;
      gap: 14px;
      min-height: 64px;
      padding: 8px 14px;
      border: 1.5px solid var(--dp-borda);
      border-radius: 12px;
      cursor: pointer;
    }
    .opcao.marcada {
      border: 2px solid var(--dp-verde);
      background: var(--dp-verde-claro);
    }
    .opcao input {
      width: 24px;
      height: 24px;
      flex: none;
      accent-color: var(--dp-verde);
    }
    .texto {
      display: flex;
      flex-direction: column;
      flex: 1;
    }
    .texto .suave {
      margin: 0;
      font-size: 1rem;
    }
    .sugerido {
      flex: none;
      padding: 2px 10px;
      border-radius: 999px;
      background: var(--dp-madeira);
      color: var(--dp-madeira-tinta);
      font-size: 0.9rem;
      font-weight: 700;
    }
    .largo {
      display: flex;
      width: 100%;
    }
  `,
})
export class NovoSabor implements OnInit {
  private readonly producao = inject(ProducaoService);
  private readonly router = inject(Router);

  protected readonly textos = textos;
  protected readonly locale = locale;
  protected readonly maximoDeReceitas = MAXIMO_DE_RECEITAS;

  protected readonly carregando = signal(true);
  protected readonly erro = signal<string | null>(null);
  private readonly data = signal('');
  protected readonly receitas = signal<ReceitaResumo[]>([]);
  protected readonly busca = signal('');

  protected readonly escolhida = signal<ReceitaResumo | null>(null);
  protected readonly quantidade = signal(1);
  protected readonly preparo = signal<Preparo | null>(null);

  /** Ingrediente → lote escolhido; nulo é "sin lote". */
  protected readonly escolhas = signal<Record<number, number | null>>({});

  protected readonly iniciando = signal(false);
  protected readonly erroAoIniciar = signal<string | null>(null);

  /** As receitas que batem com a busca, nos grupos da Carta. Nomes de sabor também acham pelo português. */
  protected readonly grupos = computed(() => {
    const ids = new Set(
      filtrar(
        this.receitas().map((r) => ({ id: r.id, nome: r.nome })),
        this.busca(),
        true,
      ).map((o) => o.id),
    );
    return ORDEM_DAS_CATEGORIAS.map((categoria) => ({
      categoria: textos().comum.categorias[categoria],
      receitas: this.receitas().filter((r) => r.categoria === categoria && ids.has(r.id)),
    })).filter((g) => g.receitas.length > 0);
  });

  protected readonly podeComecar = computed(() => {
    const preparo = this.preparo();
    const escolhas = this.escolhas();
    return (
      preparo !== null &&
      !this.iniciando() &&
      preparo.lotes.every((l) => !l.exigeLote || (escolhas[l.ingredienteId] ?? null) !== null)
    );
  });

  ngOnInit(): void {
    forkJoin({ hoje: this.producao.hoje(), receitas: this.producao.receitas() }).subscribe({
      next: ({ hoje, receitas }) => {
        if (!hoje.dia || hoje.dia.status === 'Fechado') {
          void this.router.navigate(['/']);
          return;
        }

        this.data.set(hoje.data);
        this.receitas.set(receitas);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.erro.set(mensagemDeErro(erro));
        this.carregando.set(false);
      },
    });
  }

  protected escolher(receita: ReceitaResumo): void {
    this.escolhida.set(receita);
    this.quantidade.set(1);
    this.escolhas.set({});
    this.carregarPreparo();
    window.scrollTo?.({ top: 0 });
  }

  protected trocarReceita(): void {
    this.escolhida.set(null);
    this.preparo.set(null);
    this.erroAoIniciar.set(null);
  }

  protected mudarQuantidade(diferenca: number): void {
    const nova = Math.min(MAXIMO_DE_RECEITAS, Math.max(1, this.quantidade() + diferenca));
    if (nova !== this.quantidade()) {
      this.quantidade.set(nova);
      this.carregarPreparo();
    }
  }

  protected escolherLote(ingredienteId: number, loteId: number | null): void {
    this.escolhas.update((atuais) => ({ ...atuais, [ingredienteId]: loteId }));
  }

  protected comecar(): void {
    const receita = this.escolhida();
    if (!receita || !this.podeComecar()) {
      return;
    }

    const lotes = Object.entries(this.escolhas())
      .filter((par): par is [string, number] => par[1] !== null)
      .map(([ingredienteId, loteId]) => ({ ingredienteId: Number(ingredienteId), loteId }));

    this.iniciando.set(true);
    this.erroAoIniciar.set(null);
    this.producao
      .iniciarSabor(this.data(), {
        receitaId: receita.id,
        quantidadeDeReceitas: this.quantidade(),
        lotes,
      })
      .subscribe({
        next: (dia) => {
          const numero = Math.max(...dia.sabores.map((s) => s.numero));
          void this.router.navigate(['/sabores', numero]);
        },
        error: (erro: unknown) => {
          this.erroAoIniciar.set(mensagemDeErro(erro));
          this.iniciando.set(false);
        },
      });
  }

  private carregarPreparo(): void {
    const receita = this.escolhida();
    if (!receita) {
      return;
    }

    this.preparo.set(null);
    this.producao.preparo(receita.id, this.quantidade(), this.data()).subscribe({
      next: (preparo) => {
        // Mantém o que já foi escolhido; o resto começa no lote que vence primeiro.
        const atuais = this.escolhas();
        this.escolhas.set(
          Object.fromEntries(
            preparo.lotes.map((l) => {
              const anterior = atuais[l.ingredienteId];
              const aindaExiste =
                anterior === null ? !l.exigeLote : l.disponiveis.some((d) => d.id === anterior);
              return [
                l.ingredienteId,
                anterior !== undefined && aindaExiste ? anterior : l.loteSugeridoId,
              ];
            }),
          ),
        );
        this.preparo.set(preparo);
      },
      error: (erro: unknown) => this.erroAoIniciar.set(mensagemDeErro(erro)),
    });
  }
}
