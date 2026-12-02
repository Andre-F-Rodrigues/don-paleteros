import { Component, input } from '@angular/core';
import { Idioma, idioma, trocarIdioma } from './idioma';

/**
 * Os dois idiomas escritos por extenso, lado a lado, o escolhido marcado. Cada um no próprio idioma, para quem
 * não lê o outro achar o seu.
 */
@Component({
  selector: 'app-troca-de-idioma',
  template: `
    <div
      class="troca"
      [class.escura]="escura()"
      [class.vertical]="vertical()"
      role="group"
      aria-label="Idioma / Língua"
    >
      @for (opcao of opcoes; track opcao.idioma) {
        <button
          type="button"
          lang="{{ opcao.idioma }}"
          [attr.aria-pressed]="idioma() === opcao.idioma"
          (click)="trocar(opcao.idioma)"
        >
          {{ opcao.nome }}
        </button>
      }
    </div>
  `,
  styles: `
    .troca {
      display: inline-flex;
      border: 1.5px solid var(--dp-borda);
      border-radius: 12px;
      overflow: hidden;
      background: var(--dp-branco);
    }
    button {
      min-height: 44px;
      padding: 0 14px;
      border: 0;
      background: none;
      font: inherit;
      font-size: 1rem;
      color: var(--dp-texto-suave);
      cursor: pointer;
    }
    button[aria-pressed='true'] {
      background: var(--dp-verde);
      color: var(--dp-branco);
      font-weight: 700;
    }
    .vertical {
      display: flex;
      flex-direction: column;
    }
    .escura {
      border-color: rgb(255 255 255 / 0.35);
      background: transparent;
    }
    .escura button {
      color: rgb(255 255 255 / 0.85);
    }
    .escura button[aria-pressed='true'] {
      background: var(--dp-madeira);
      color: var(--dp-verde);
    }
  `,
})
export class TrocaDeIdioma {
  /** Sobre o fundo verde da barra. */
  readonly escura = input(false);
  /** Um embaixo do outro, na coluna estreita do computador. */
  readonly vertical = input(false);

  protected readonly idioma = idioma;
  protected readonly opcoes: { idioma: Idioma; nome: string }[] = [
    { idioma: 'es', nome: 'Español' },
    { idioma: 'pt-BR', nome: 'Português' },
  ];

  protected trocar(novo: Idioma): void {
    trocarIdioma(novo);
  }
}
