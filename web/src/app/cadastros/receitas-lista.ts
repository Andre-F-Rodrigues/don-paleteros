import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { mensagemDeErro } from '../api/erros';
import { ReceitaResumo } from '../api/modelos';
import { filtrar } from '../busca/filtrar';
import { textos } from '../idioma/idioma';
import { ORDEM_DAS_CATEGORIAS } from '../producao/textos';
import { ReceitasService } from './receitas.service';

/**
 * As receitas, nos grupos da Carta, com busca (também pelo português: "morango" → Fresa). Cada uma é um cartão que
 * abre o detalhe; as desativadas ficam no fim do grupo, tracejadas.
 */
@Component({
  selector: 'app-receitas-lista',
  imports: [MatButtonModule, MatFormFieldModule, MatInputModule, RouterLink],
  template: `
    @let t = textos().recetas;
    @let comum = textos().comum;
    <header class="cabecalho">
      <h1>{{ t.titulo }}</h1>
      <a mat-flat-button class="botao-grande" routerLink="/gestion/recetas/nueva"
        >+ {{ t.nueva }}</a
      >
    </header>

    @if (erro(); as mensagem) {
      <p class="erro" role="alert">{{ mensagem }}</p>
    }
    @if (!carregando() && todas().length === 0) {
      <p class="suave">{{ t.nenhuma }}</p>
    } @else {
      <mat-form-field appearance="outline" class="busca">
        <mat-label>{{ t.buscar }}</mat-label>
        <input
          matInput
          type="search"
          autocomplete="off"
          [attr.aria-label]="t.buscar"
          [placeholder]="comum.busca.digite"
          [value]="busca()"
          (input)="busca.set($any($event.target).value)"
        />
      </mat-form-field>
    }

    @for (grupo of grupos(); track grupo.categoria) {
      <section>
        <h2>{{ grupo.categoria }}</h2>
        <div class="receitas">
          @for (r of grupo.receitas; track r.id) {
            <a
              class="receita"
              [class.inativa]="!r.ativa"
              [routerLink]="['/gestion/recetas', r.id]"
              [attr.data-testid]="'receita-' + r.id"
            >
              <strong>{{ r.nome }}</strong>
              <span class="detalhe">
                {{ t.resumo(r.versaoAtiva, r.rendimentoPorReceita) }} ·
                {{ r.pasteuriza ? comum.sePasteuriza : comum.semPasteurizar }}
              </span>
              @if (!r.ativa) {
                <span class="etiqueta">{{ t.desactivada }}</span>
              }
            </a>
          }
        </div>
      </section>
    } @empty {
      @if (busca().trim()) {
        <p class="suave" role="status">{{ t.nenhumaPara(busca()) }}</p>
      }
    }
  `,
  styles: `
    :host {
      display: block;
      max-width: 960px;
    }
    .cabecalho {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      margin-bottom: 16px;
    }
    h1 {
      font-size: 1.75rem;
      margin: 0;
    }
    h2 {
      font-size: 1.25rem;
      margin: 8px 0 10px;
    }
    .suave {
      color: var(--dp-texto-suave);
    }
    .busca {
      width: 100%;
    }
    section {
      margin-bottom: 16px;
    }
    .receitas {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(min(100%, 260px), 1fr));
      gap: 10px;
    }
    .receita {
      display: flex;
      flex-direction: column;
      gap: 4px;
      min-height: 72px;
      padding: 14px 16px;
      border: 1.5px solid var(--dp-borda);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
      color: var(--dp-texto);
      text-decoration: none;
    }
    .receita:hover {
      border-color: var(--dp-verde);
    }
    .receita strong {
      font-size: 1.15rem;
    }
    .detalhe {
      color: var(--dp-texto-suave);
      font-size: 0.95rem;
    }
    .inativa {
      background: transparent;
      border-style: dashed;
    }
    .inativa strong {
      color: var(--dp-texto-suave);
    }
    .etiqueta {
      align-self: flex-start;
      padding: 2px 10px;
      border-radius: 999px;
      background: var(--dp-verde-claro);
      font-size: 0.9rem;
      font-weight: 700;
    }
  `,
})
export class ReceitasLista implements OnInit {
  protected readonly textos = textos;
  private readonly receitas = inject(ReceitasService);

  protected readonly todas = signal<ReceitaResumo[]>([]);
  protected readonly carregando = signal(true);
  protected readonly erro = signal<string | null>(null);
  protected readonly busca = signal('');

  protected readonly grupos = computed(() => {
    const ids = new Set(
      filtrar(
        this.todas().map((r) => ({ id: r.id, nome: r.nome })),
        this.busca(),
        true,
      ).map((o) => o.id),
    );
    return ORDEM_DAS_CATEGORIAS.map((categoria) => ({
      categoria: textos().comum.categorias[categoria],
      // As ativas primeiro; as desativadas ficam no fim do grupo.
      receitas: this.todas()
        .filter((r) => r.categoria === categoria && ids.has(r.id))
        .sort((a, b) => Number(b.ativa) - Number(a.ativa)),
    })).filter((g) => g.receitas.length > 0);
  });

  ngOnInit(): void {
    this.receitas.todas().subscribe({
      next: (lista) => {
        this.todas.set(lista);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.erro.set(mensagemDeErro(erro));
        this.carregando.set(false);
      },
    });
  }
}
