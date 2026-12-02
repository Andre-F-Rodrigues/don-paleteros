import { Injectable, effect, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterStateSnapshot, TitleStrategy } from '@angular/router';
import { Textos } from './es';
import { textos } from './idioma';

type ChaveDoTitulo = keyof Textos['titulos'];

/**
 * O título da aba no idioma escolhido. Cada rota dá a chave (`title: 'hoy'`); trocar de idioma reescreve o título
 * da tela aberta, sem esperar a próxima navegação.
 */
@Injectable({ providedIn: 'root' })
export class TituloNoIdioma extends TitleStrategy {
  private readonly title = inject(Title);
  private chave: string | undefined;

  constructor() {
    super();
    effect(() => this.aplicar(textos()));
  }

  override updateTitle(snapshot: RouterStateSnapshot): void {
    this.chave = this.buildTitle(snapshot);
    this.aplicar(textos());
  }

  private aplicar(t: Textos): void {
    const nome =
      this.chave && this.chave in t.titulos ? t.titulos[this.chave as ChaveDoTitulo] : undefined;
    this.title.setTitle(nome ? `${nome} · Don Paleteros` : 'Don Paleteros');
  }
}
