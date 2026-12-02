import { registerLocaleData } from '@angular/common';
import localeEs from '@angular/common/locales/es';
import localePt from '@angular/common/locales/pt';
import { computed, signal } from '@angular/core';
import { es, Textos } from './es';
import { ptBR } from './pt-BR';

// Os dois, já na carga do módulo: qualquer tela (e teste) que use o idioma tem datas e números prontos.
registerLocaleData(localeEs, 'es-ES');
registerLocaleData(localePt, 'pt-BR');

export type Idioma = 'es' | 'pt-BR';

const CHAVE = 'don-paleteros.idioma';

const DICIONARIOS: Record<Idioma, Textos> = { es, 'pt-BR': ptBR };

/** O locale do Angular para datas e números: "martes, 1 de diciembre" ou "terça-feira, 1 de dezembro". */
const LOCALES: Record<Idioma, string> = { es: 'es-ES', 'pt-BR': 'pt-BR' };

/** A escolha fica no aparelho. Sem acesso ao armazenamento (janela privada), fica o espanhol. */
function lerEscolha(): Idioma {
  try {
    return localStorage.getItem(CHAVE) === 'pt-BR' ? 'pt-BR' : 'es';
  } catch {
    return 'es';
  }
}

/**
 * O idioma da tela, num signal só para o app inteiro: as telas leem `textos()` e se redesenham sozinhas quando
 * ele muda, sem recarregar. Relatório, nomes de receitas e de ingredientes ficam como estão (em espanhol).
 */
export const idioma = signal<Idioma>(lerEscolha());
export const textos = computed(() => DICIONARIOS[idioma()]);
export const locale = computed(() => LOCALES[idioma()]);

export function trocarIdioma(novo: Idioma): void {
  idioma.set(novo);
  document.documentElement.lang = novo;
  try {
    localStorage.setItem(CHAVE, novo);
  } catch {
    // Sem armazenamento, vale só até fechar o app.
  }
}
