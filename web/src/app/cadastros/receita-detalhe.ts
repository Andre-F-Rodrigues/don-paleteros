import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { mensagemDeErro } from '../api/erros';
import { ReceitaDetalhe, VersaoDaReceita } from '../api/modelos';
import { locale, textos } from '../idioma/idioma';
import { ReceitasService } from './receitas.service';

/** Uma versão da receita: rendimento, ingredientes e, se for antiga, o botão para voltar a ela. */
@Component({
  selector: 'app-cartao-de-versao',
  imports: [DatePipe, DecimalPipe, MatButtonModule],
  template: `
    @let t = textos().recetas;
    @let comum = textos().comum;
    @let v = versao();
    <article class="versao" [class.antiga]="!v.ativa" [attr.data-testid]="'versao-' + v.numero">
      <div class="linha">
        <strong>{{ t.versao(v.numero) }}{{ v.ativa ? t.emUso : '' }}</strong>
        <span class="suave">{{ v.criadaEm | date: 'mediumDate' : undefined : locale() }}</span>
      </div>
      <p class="suave">
        {{ t.rinde(v.rendimentoPorReceita) }} ·
        {{ v.pasteuriza ? comum.sePasteuriza : comum.semPasteurizar }}
        @if (v.motivo) {
          · {{ v.motivo }}
        }
      </p>
      <table class="itens">
        <tbody>
          @for (i of v.itens; track i.ingredienteId + i.etapa) {
            <tr>
              <td>
                {{ i.ingrediente }}
                @if (i.etapa !== 'Massa') {
                  <span class="suave">({{ comum.etapas[i.etapa].toLowerCase() }})</span>
                }
              </td>
              <td class="numero quanto">
                {{ i.quantidade | number: '1.0-3' : locale() }} {{ comum.simbolos[i.unidade] }}
              </td>
            </tr>
          }
        </tbody>
      </table>
      @if (!v.ativa) {
        <button mat-stroked-button class="botao-grande" type="button" (click)="voltar.emit()">
          {{ t.volverAEstaVersion }}
        </button>
      }
    </article>
  `,
  styles: `
    :host {
      display: block;
    }
    .versao {
      padding: 16px 20px;
      border: 2.5px solid var(--dp-verde);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
    }
    .versao.antiga {
      margin-top: 10px;
      border: 1.5px solid var(--dp-borda);
      background: transparent;
    }
    .suave {
      color: var(--dp-texto-suave);
      margin: 4px 0 10px;
    }
    .linha {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: 4px 16px;
      font-size: 1.15rem;
    }
    .linha .suave {
      margin: 0;
      font-size: 1rem;
    }
    .itens {
      width: 100%;
      border-collapse: collapse;
      margin-bottom: 8px;
    }
    .itens td {
      padding: 8px 2px;
      border-bottom: 1px solid var(--dp-verde-claro);
    }
    .itens tr:last-child td {
      border-bottom: 0;
    }
    .quanto {
      text-align: right;
      white-space: nowrap;
    }
  `,
})
class CartaoDeVersao {
  readonly versao = input.required<VersaoDaReceita>();
  readonly voltar = output();
  protected readonly textos = textos;
  protected readonly locale = locale;
}

/**
 * O histórico de um sabor: a versão em uso destacada e as antigas guardadas, fechadas, como a fábrica pediu
 * ("mango 2024" e "mango 2027"). Uma versão antiga pode voltar a ser a usada.
 */
@Component({
  selector: 'app-receita-detalhe',
  imports: [MatButtonModule, MatProgressSpinnerModule, RouterLink, CartaoDeVersao],
  template: `
    @let t = textos().recetas;
    @let comum = textos().comum;
    @if (carregando()) {
      <div class="centro"><mat-spinner diameter="48" [attr.aria-label]="comum.cargando" /></div>
    } @else if (receita(); as r) {
      <header class="cabecalho">
        <div>
          <p class="chapeu">
            {{ comum.categorias[r.categoria] }} · {{ r.ativa ? t.activa : t.desactivada }}
          </p>
          <h1>{{ r.nome }}</h1>
        </div>
        <a
          mat-flat-button
          class="botao-grande"
          [routerLink]="['/gestion/recetas', r.id, 'nueva-version']"
          >{{ t.nuevaVersion }}</a
        >
      </header>

      @if (erroAoSalvar(); as mensagem) {
        <p class="erro" role="alert">{{ mensagem }}</p>
      }

      @for (v of emUso(); track v.numero) {
        <app-cartao-de-versao [versao]="v" />
      }

      <!-- As antigas ficam guardadas (o histórico que a inspeção pode pedir), fechadas para não confundir. -->
      @if (antigas().length > 0) {
        <details class="antigas">
          <summary>{{ t.versoesAntigas(antigas().length) }}</summary>
          @for (v of antigas(); track v.numero) {
            <app-cartao-de-versao [versao]="v" (voltar)="reativarVersao(v.numero)" />
          }
        </details>
      }

      <div class="sabor" [class.confirmando]="confirmandoDesativar()">
        @if (confirmandoDesativar()) {
          <p class="pergunta">{{ t.confirmarDesativar(r.nome) }}</p>
          <div class="acoes">
            <button mat-flat-button class="botao-grande" type="button" (click)="desativar()">
              {{ t.siDesactivar }}
            </button>
            <button
              mat-stroked-button
              class="botao-grande"
              type="button"
              (click)="confirmandoDesativar.set(false)"
            >
              {{ comum.cancelar }}
            </button>
          </div>
        } @else if (r.ativa) {
          <button
            mat-stroked-button
            class="botao-grande"
            type="button"
            (click)="confirmandoDesativar.set(true)"
          >
            {{ t.desactivarSabor }}
          </button>
        } @else {
          <button mat-flat-button class="botao-grande" type="button" (click)="reativarSabor()">
            {{ t.reactivarSabor }}
          </button>
        }
      </div>
      <a mat-stroked-button class="botao-grande voltar" routerLink="/gestion/recetas">{{
        t.volverALasRecetas
      }}</a>
    } @else {
      <p class="erro" role="alert">{{ erro() }}</p>
      <a mat-stroked-button class="botao-grande" routerLink="/gestion/recetas">{{
        t.volverALasRecetas
      }}</a>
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
    .cabecalho {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-end;
      justify-content: space-between;
      gap: 12px;
      margin-bottom: 16px;
    }
    h1 {
      font-size: 1.75rem;
      margin: 0;
    }
    .antigas {
      margin-top: 12px;
    }
    summary {
      display: flex;
      align-items: center;
      min-height: 56px;
      padding: 0 16px;
      border: 1.5px solid var(--dp-borda);
      border-radius: 12px;
      font-weight: 700;
      cursor: pointer;
    }
    .sabor {
      margin: 24px 0 8px;
    }
    .sabor.confirmando {
      padding: 14px 16px;
      border: 2px solid var(--dp-fresa);
      border-radius: 12px;
      background: var(--dp-fresa-fundo);
    }
    .pergunta {
      margin: 0 0 10px;
      color: var(--dp-fresa);
      font-weight: 700;
    }
    .acoes {
      display: flex;
      flex-wrap: wrap;
      gap: 10px;
    }
    .voltar {
      margin-top: 8px;
    }
  `,
})
export class ReceitaDetalheTela implements OnInit {
  private readonly receitas = inject(ReceitasService);
  private readonly rota = inject(ActivatedRoute);

  protected readonly textos = textos;

  protected readonly carregando = signal(true);
  protected readonly erro = signal<string | null>(null);
  protected readonly receita = signal<ReceitaDetalhe | null>(null);
  protected readonly erroAoSalvar = signal<string | null>(null);
  protected readonly confirmandoDesativar = signal(false);
  private id = 0;

  private readonly versoesDaMaisNova = computed(() =>
    [...(this.receita()?.versoes ?? [])].sort((a, b) => b.numero - a.numero),
  );
  protected readonly emUso = computed(() => this.versoesDaMaisNova().filter((v) => v.ativa));
  protected readonly antigas = computed(() => this.versoesDaMaisNova().filter((v) => !v.ativa));

  ngOnInit(): void {
    this.id = Number(this.rota.snapshot.paramMap.get('id'));
    this.receitas.receita(this.id).subscribe({
      next: (receita) => {
        this.receita.set(receita);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.erro.set(mensagemDeErro(erro));
        this.carregando.set(false);
      },
    });
  }

  protected reativarVersao(numero: number): void {
    this.salvar(this.receitas.reativarVersao(this.id, numero));
  }

  protected desativar(): void {
    this.salvar(this.receitas.desativar(this.id));
  }

  protected reativarSabor(): void {
    this.salvar(this.receitas.reativar(this.id));
  }

  private salvar(chamada: Observable<ReceitaDetalhe>): void {
    this.erroAoSalvar.set(null);
    chamada.subscribe({
      next: (receita) => {
        this.receita.set(receita);
        this.confirmandoDesativar.set(false);
      },
      error: (erro: unknown) => this.erroAoSalvar.set(mensagemDeErro(erro)),
    });
  }
}
