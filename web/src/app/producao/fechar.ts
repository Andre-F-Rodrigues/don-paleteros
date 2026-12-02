import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Router, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { mensagemDeErro } from '../api/erros';
import { textos } from '../idioma/idioma';
import { EstadoDeVolta } from './estado-de-volta';
import { ProducaoService } from './producao.service';

/**
 * Fechar o dia: a limpeza de cada equipamento, que é o último registro que a inspeção pede. Cada item é um
 * quadro grande para tocar; a contagem fica à vista e, se tentar fechar antes, diz o que falta, em vez de um
 * botão apagado sem explicação.
 */
@Component({
  selector: 'app-fechar',
  imports: [MatButtonModule, MatProgressSpinnerModule, RouterLink],
  template: `
    @let t = textos().cerrar;
    @let comum = textos().comum;
    @if (carregando()) {
      <div class="centro"><mat-spinner diameter="48" [attr.aria-label]="comum.cargando" /></div>
    } @else if (erro(); as mensagem) {
      <p class="erro" role="alert">{{ mensagem }}</p>
      <a mat-stroked-button class="botao-grande" routerLink="/">{{ comum.volver }}</a>
    } @else if (emAndamento().length > 0) {
      <h1>{{ t.titulo }}</h1>
      <p class="erro" role="alert">{{ t.antesTermine(emAndamento().join(', ')) }}</p>
      <a mat-stroked-button class="botao-grande" routerLink="/">{{ comum.volver }}</a>
    } @else {
      <header>
        <h1>{{ t.titulo }}</h1>
        <p class="suave">{{ t.explicacao }}</p>
      </header>

      <div class="topo">
        <p class="contagem numero" data-testid="contagem" aria-live="polite">
          {{ t.contagem(limpos().size, itens().length) }}
        </p>
        <button mat-stroked-button class="botao-grande" type="button" (click)="marcarTudo()">
          {{ t.todoLimpio }}
        </button>
      </div>

      <div class="itens">
        @for (item of itens(); track item) {
          <label class="item" [class.marcado]="limpos().has(item)">
            <input
              type="checkbox"
              [checked]="limpos().has(item)"
              (change)="alternar(item, $any($event.target).checked)"
            />
            <span>{{ item }}</span>
          </label>
        }
      </div>

      <div class="barra-de-acao">
        @if (tentouFechar() && faltam().length > 0) {
          <p class="erro" role="alert">{{ t.faltan(faltam().join(', ')) }}</p>
        }
        @if (erroAoFechar(); as mensagem) {
          <p class="erro" role="alert">{{ mensagem }}</p>
        }
        <button
          mat-flat-button
          class="botao-grande largo"
          type="button"
          [disabled]="fechando()"
          (click)="fechar()"
        >
          {{ fechando() ? t.cerrando : t.titulo }}
        </button>
      </div>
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
    .suave {
      margin: 4px 0 16px;
      color: var(--dp-texto-suave);
    }
    .topo {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      margin-bottom: 12px;
    }
    .contagem {
      margin: 0;
      font-size: 1.5rem;
    }
    .itens {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(min(100%, 200px), 1fr));
      gap: 10px;
    }
    .item {
      display: flex;
      align-items: center;
      gap: 14px;
      min-height: 64px;
      padding: 8px 16px;
      border: 1.5px solid var(--dp-borda);
      border-radius: 12px;
      background: var(--dp-branco);
      font-size: 1.15rem;
      cursor: pointer;
    }
    .item.marcado {
      border: 2px solid var(--dp-kiwi);
      background: var(--dp-kiwi-fundo);
      font-weight: 700;
    }
    .item input {
      width: 26px;
      height: 26px;
      flex: none;
      accent-color: var(--dp-kiwi);
    }
    .erro {
      margin: 0;
    }
    .largo {
      display: flex;
      width: 100%;
    }
    .voltar {
      margin-top: 16px;
    }
  `,
})
export class Fechar implements OnInit {
  private readonly producao = inject(ProducaoService);
  private readonly router = inject(Router);

  protected readonly textos = textos;
  protected readonly carregando = signal(true);
  protected readonly erro = signal<string | null>(null);
  protected readonly itens = signal<string[]>([]);
  protected readonly limpos = signal(new Set<string>());
  protected readonly emAndamento = signal<string[]>([]);
  protected readonly fechando = signal(false);
  protected readonly erroAoFechar = signal<string | null>(null);
  /** O "Faltan: …" só aparece depois de tentar fechar: antes, a contagem basta. */
  protected readonly tentouFechar = signal(false);
  private data = '';

  protected readonly faltam = computed(() => this.itens().filter((i) => !this.limpos().has(i)));

  ngOnInit(): void {
    forkJoin({ hoje: this.producao.hoje(), configuracao: this.producao.configuracao() }).subscribe({
      next: ({ hoje, configuracao }) => {
        if (!hoje.dia || hoje.dia.status === 'Fechado') {
          void this.router.navigate(['/']);
          return;
        }

        this.data = hoje.data;
        this.itens.set(configuracao.limpeza);
        this.emAndamento.set(
          hoje.dia.sabores.filter((s) => s.status === 'EmAndamento').map((s) => s.nomeReceita),
        );
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.erro.set(mensagemDeErro(erro));
        this.carregando.set(false);
      },
    });
  }

  protected alternar(item: string, marcado: boolean): void {
    this.limpos.update((atuais) => {
      const novos = new Set(atuais);
      if (marcado) {
        novos.add(item);
      } else {
        novos.delete(item);
      }

      return novos;
    });
  }

  protected marcarTudo(): void {
    this.limpos.set(new Set(this.itens()));
  }

  protected fechar(): void {
    this.tentouFechar.set(true);
    if (this.faltam().length > 0) {
      return;
    }

    this.fechando.set(true);
    this.erroAoFechar.set(null);
    this.producao.fecharDia(this.data, this.itens()).subscribe({
      next: () => {
        const estado: EstadoDeVolta = { aviso: textos().hoy.diaCerradoAviso };
        void this.router.navigate(['/'], { state: estado });
      },
      error: (erro: unknown) => {
        this.erroAoFechar.set(mensagemDeErro(erro));
        this.fechando.set(false);
      },
    });
  }
}
