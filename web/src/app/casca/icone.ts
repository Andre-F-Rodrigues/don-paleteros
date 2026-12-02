import { Component, input } from '@angular/core';

export type NomeDoIcone = 'hoy' | 'entrada' | 'registros' | 'gestion' | 'contrasena' | 'salir';

/**
 * Os poucos ícones da navegação, desenhados aqui: sem fonte de ícones para baixar. Sempre ao lado de uma palavra,
 * nunca sozinhos (são decorativos para o leitor de tela).
 */
@Component({
  selector: 'app-icone',
  template: `
    <svg
      viewBox="0 0 24 24"
      width="26"
      height="26"
      fill="none"
      stroke="currentColor"
      stroke-width="2"
      stroke-linecap="round"
      stroke-linejoin="round"
      aria-hidden="true"
      focusable="false"
    >
      @switch (nome()) {
        @case ('hoy') {
          <path d="M3 10.5 12 3l9 7.5V20a1 1 0 0 1-1 1h-5v-6H9v6H4a1 1 0 0 1-1-1z" />
        }
        @case ('entrada') {
          <path d="M21 8 12 3 3 8v8l9 5 9-5z" />
          <path d="m3 8 9 5 9-5" />
          <path d="M12 13v8" />
        }
        @case ('registros') {
          <path d="M9 3h6v3H9z" />
          <path d="M7 4.5H5V21h14V4.5h-2" />
          <path d="M8.5 11h7M8.5 15h5" />
        }
        @case ('gestion') {
          <path d="M4 6h9M17 6h3M4 12h3M11 12h9M4 18h11M19 18h1" />
          <circle cx="15" cy="6" r="2" />
          <circle cx="9" cy="12" r="2" />
          <circle cx="17" cy="18" r="2" />
        }
        @case ('contrasena') {
          <rect x="5" y="11" width="14" height="10" rx="2" />
          <path d="M8 11V8a4 4 0 0 1 8 0v3" />
        }
        @case ('salir') {
          <path d="M14 4h4a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-4" />
          <path d="M9 16l-4-4 4-4M5 12h10" />
        }
      }
    </svg>
  `,
  styles: `
    :host {
      display: inline-flex;
    }
  `,
})
export class Icone {
  readonly nome = input.required<NomeDoIcone>();
}
