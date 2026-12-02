import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { idioma } from './idioma/idioma';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: '<router-outlet />',
})
export class App {
  constructor() {
    // O leitor de tela e o corretor do teclado seguem o idioma escolhido no aparelho.
    document.documentElement.lang = idioma();
  }
}
