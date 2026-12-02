import {
  Component,
  ElementRef,
  computed,
  effect,
  forwardRef,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { textos } from '../idioma/idioma';
import { OpcaoDeBusca, filtrar, normalizar } from './filtrar';

let proximoId = 0;

/**
 * Um campo de escolha com busca, para as listas que crescem (fornecedores, produtos, ingredientes). Digitar filtra
 * sem ligar para acento nem maiúscula; tocar abre a lista inteira. O valor do formulário é o id da opção escolhida:
 * texto solto não vale, e quem sai do campo sem escolher volta para o que estava. Com `glossario`, acha também
 * pelo português ("morango" → Fresa).
 *
 * A lista fica no próprio componente (não num overlay), com o padrão "combobox" de acessibilidade: setas, Enter e Esc.
 */
@Component({
  selector: 'app-campo-de-busca',
  imports: [MatFormFieldModule, MatInputModule],
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => CampoDeBusca), multi: true },
  ],
  template: `
    @let t = textos().comum.busca;
    <mat-form-field appearance="outline" class="campo">
      <mat-label>{{ rotulo() }}</mat-label>
      <input
        #entrada
        matInput
        role="combobox"
        autocomplete="off"
        aria-autocomplete="list"
        [attr.aria-label]="rotuloAcessivel() || rotulo()"
        [attr.aria-expanded]="aberta()"
        [attr.aria-controls]="idDaLista"
        [attr.aria-activedescendant]="aberta() && ativa() >= 0 ? idDaLista + '-' + ativa() : null"
        [placeholder]="t.digite"
        [value]="texto()"
        [disabled]="desativado()"
        (input)="digitar($any($event.target).value)"
        (focus)="abrir()"
        (click)="abrir()"
        (keydown)="tecla($event)"
        (blur)="sair()"
      />
      <button
        matSuffix
        type="button"
        class="seta"
        tabindex="-1"
        [attr.aria-label]="t.verLista"
        [disabled]="desativado()"
        (mousedown)="$event.preventDefault(); alternar()"
      >
        <svg viewBox="0 0 24 24" width="24" height="24" aria-hidden="true">
          <path
            d="m6 9 6 6 6-6"
            fill="none"
            stroke="currentColor"
            stroke-width="2.5"
            stroke-linecap="round"
          />
        </svg>
      </button>
    </mat-form-field>

    @if (aberta()) {
      <ul
        class="lista"
        role="listbox"
        [class.para-cima]="paraCima()"
        [id]="idDaLista"
        [attr.aria-label]="rotuloAcessivel() || rotulo()"
      >
        @for (opcao of filtradas(); track opcao.id; let i = $index) {
          <li
            role="option"
            [id]="idDaLista + '-' + i"
            [class.ativa]="i === ativa()"
            [attr.aria-selected]="opcao.id === valor()"
            (mousedown)="$event.preventDefault(); escolher(opcao)"
          >
            <span class="nome">{{ opcao.nome }}</span>
            @if (opcao.detalhe) {
              <span class="detalhe">{{ opcao.detalhe }}</span>
            }
          </li>
        } @empty {
          <li class="vazio" role="option" aria-disabled="true">{{ t.nenhum(texto()) }}</li>
        }
      </ul>
    }
  `,
  styles: `
    :host {
      display: block;
      position: relative;
    }
    .campo {
      width: 100%;
    }
    .seta {
      display: grid;
      place-items: center;
      width: 44px;
      height: 44px;
      margin-right: 4px;
      border: 0;
      border-radius: 10px;
      background: none;
      color: var(--dp-texto-suave);
      cursor: pointer;
    }
    .lista {
      position: absolute;
      z-index: 5;
      top: 60px;
      left: 0;
      right: 0;
      max-height: min(50vh, 340px);
      overflow-y: auto;
      margin: 0;
      padding: 6px;
      list-style: none;
      background: var(--dp-branco);
      border: 1.5px solid var(--dp-verde);
      border-radius: 12px;
      box-shadow: 0 8px 24px rgb(18 48 31 / 0.18);
    }
    .lista.para-cima {
      top: auto;
      bottom: 82px; /* acima do campo, sem cobrir o rótulo */
      box-shadow: 0 -8px 24px rgb(18 48 31 / 0.18);
    }
    li {
      display: flex;
      flex-direction: column;
      justify-content: center;
      min-height: 56px;
      padding: 6px 14px;
      border-radius: 10px;
      cursor: pointer;
    }
    li.ativa,
    li:hover {
      background: var(--dp-verde-claro);
    }
    li[aria-selected='true'] {
      font-weight: 700;
    }
    .detalhe {
      font-size: 0.95rem;
      color: var(--dp-texto-suave);
    }
    li.vazio {
      cursor: default;
      color: var(--dp-texto-suave);
      background: none;
    }
  `,
})
export class CampoDeBusca implements ControlValueAccessor {
  readonly opcoes = input.required<OpcaoDeBusca[]>();
  readonly rotulo = input.required<string>();
  /** Para o leitor de tela e os testes, quando o rótulo visível é curto ("Lote" de quê?). */
  readonly rotuloAcessivel = input('');
  /** Procura também pelo português das palavras (ingredientes). */
  readonly glossario = input(false);

  protected readonly textos = textos;
  protected readonly idDaLista = `busca-${++proximoId}`;

  protected readonly valor = signal<number | null>(null);
  protected readonly texto = signal('');
  protected readonly aberta = signal(false);
  protected readonly paraCima = signal(false);
  protected readonly ativa = signal(-1);
  protected readonly desativado = signal(false);
  /** Enquanto digita, o texto é da pessoa; fora disso, é o nome da opção escolhida. */
  private readonly editando = signal(false);

  private readonly entrada = viewChild.required<ElementRef<HTMLInputElement>>('entrada');

  /** Com o nome da escolhida no campo (acabou de escolher, ou abriu de novo), mostra a lista inteira. */
  protected readonly filtradas = computed(() => {
    const escolhida = this.escolhida();
    const digitado =
      this.editando() && !(escolhida && normalizar(this.texto()) === normalizar(escolhida.nome))
        ? this.texto()
        : '';
    return filtrar(this.opcoes(), digitado, this.glossario());
  });

  private readonly escolhida = computed(
    () => this.opcoes().find((o) => o.id === this.valor()) ?? null,
  );

  private aoMudar: (valor: number | null) => void = () => undefined;
  private aoTocar: () => void = () => undefined;

  constructor() {
    // As opções podem chegar depois do valor (vêm da API): o nome aparece quando chegarem.
    effect(() => {
      const escolhida = this.escolhida();
      if (!this.editando()) {
        this.texto.set(escolhida?.nome ?? '');
      }
    });
  }

  writeValue(valor: number | null): void {
    this.editando.set(false);
    this.valor.set(valor ?? null);
  }

  registerOnChange(funcao: (valor: number | null) => void): void {
    this.aoMudar = funcao;
  }

  registerOnTouched(funcao: () => void): void {
    this.aoTocar = funcao;
  }

  setDisabledState(desativado: boolean): void {
    this.desativado.set(desativado);
  }

  protected abrir(): void {
    if (this.desativado()) {
      return;
    }

    if (!this.aberta()) {
      this.paraCima.set(this.faltaEspacoAbaixo());
    }
    this.aberta.set(true);
    this.ativa.set(this.filtradas().findIndex((o) => o.id === this.valor()));
  }

  /**
   * Como as listas nativas: perto do fim da tela (no celular, a barra de baixo e o teclado ocupam espaço), a lista
   * abre para cima, se em cima houver mais lugar.
   */
  private faltaEspacoAbaixo(): boolean {
    const caixa = this.entrada().nativeElement.getBoundingClientRect();
    const altura = window.visualViewport?.height ?? window.innerHeight;
    const abaixo = altura - caixa.bottom - 80; // a barra de navegação do celular
    return abaixo < 240 && caixa.top > abaixo;
  }

  protected alternar(): void {
    if (this.aberta()) {
      this.aberta.set(false);
      return;
    }

    this.entrada().nativeElement.focus();
    this.abrir();
  }

  protected digitar(texto: string): void {
    this.editando.set(true);
    this.texto.set(texto);
    this.aberta.set(true);
    this.ativa.set(this.filtradas().length > 0 ? 0 : -1);
  }

  protected escolher(opcao: OpcaoDeBusca): void {
    this.editando.set(false);
    this.aberta.set(false);
    this.texto.set(opcao.nome);
    if (opcao.id !== this.valor()) {
      this.valor.set(opcao.id);
      this.aoMudar(opcao.id);
    }
  }

  protected tecla(evento: KeyboardEvent): void {
    const total = this.filtradas().length;
    switch (evento.key) {
      case 'ArrowDown':
        evento.preventDefault();
        if (!this.aberta()) {
          this.abrir();
        } else if (total > 0) {
          this.ativa.set((this.ativa() + 1) % total);
        }
        break;
      case 'ArrowUp':
        evento.preventDefault();
        if (total > 0) {
          this.ativa.set(this.ativa() <= 0 ? total - 1 : this.ativa() - 1);
        }
        break;
      case 'Enter': {
        // Enter escolhe; não envia o formulário em volta.
        const opcao = this.filtradas()[this.ativa()];
        if (this.aberta() && opcao) {
          evento.preventDefault();
          this.escolher(opcao);
        }
        break;
      }
      case 'Escape':
        if (this.aberta()) {
          evento.preventDefault();
          this.aberta.set(false);
        }
        break;
    }
  }

  /** Saiu sem escolher: se o texto é exatamente o nome de uma opção, vale ela; senão, volta ao que estava. */
  protected sair(): void {
    this.aberta.set(false);
    if (this.editando()) {
      const digitado = normalizar(this.texto());
      const iguais = this.opcoes().filter((o) => normalizar(o.nome) === digitado);
      if (iguais.length === 1) {
        this.escolher(iguais[0]);
      } else {
        this.editando.set(false);
        this.texto.set(this.escolhida()?.nome ?? '');
      }
    }
    this.aoTocar();
  }
}
