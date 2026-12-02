import { ComponentFixture, TestBed } from '@angular/core/testing';
import { es } from './es';
import { idioma, locale, textos, trocarIdioma } from './idioma';
import { ptBR } from './pt-BR';
import { TrocaDeIdioma } from './troca-de-idioma';

/** Todas as chaves, com o caminho: "hoy.passos.ph.botao". Funções e listas contam como folha. */
function chaves(objeto: object, prefixo = ''): string[] {
  return Object.entries(objeto).flatMap(([chave, valor]) => {
    const caminho = prefixo ? `${prefixo}.${chave}` : chave;
    return valor !== null && typeof valor === 'object' && !Array.isArray(valor)
      ? chaves(valor, caminho)
      : [caminho];
  });
}

function valor(objeto: object, caminho: string): unknown {
  return caminho
    .split('.')
    .reduce<unknown>((atual, parte) => (atual as Record<string, unknown>)[parte], objeto);
}

describe('Idioma', () => {
  afterEach(() => trocarIdioma('es'));

  it('o português tem exatamente as mesmas chaves do espanhol', () => {
    const doEspanhol = chaves(es).sort();
    const doPortugues = chaves(ptBR).sort();

    expect(doPortugues.filter((c) => !doEspanhol.includes(c))).toEqual([]);
    expect(doEspanhol.filter((c) => !doPortugues.includes(c))).toEqual([]);
  });

  it('nenhum texto vazio, e funções e listas do mesmo tipo e tamanho nos dois', () => {
    for (const caminho of chaves(es)) {
      const noEspanhol = valor(es, caminho);
      const noPortugues = valor(ptBR, caminho);

      expect(typeof noPortugues, caminho).toBe(typeof noEspanhol);
      if (typeof noEspanhol === 'string') {
        expect((noPortugues as string).trim().length, caminho).toBeGreaterThan(0);
      }
      if (typeof noEspanhol === 'function') {
        expect((noPortugues as (...a: unknown[]) => unknown).length, caminho).toBe(
          noEspanhol.length,
        );
      }
      if (Array.isArray(noEspanhol)) {
        expect((noPortugues as unknown[]).length, caminho).toBe(noEspanhol.length);
      }
    }
  });

  it('começa em espanhol e troca textos, locale e o lang da página', () => {
    expect(idioma()).toBe('es');
    expect(textos().hoy.titulo).toBe('Producción de hoy');

    trocarIdioma('pt-BR');

    expect(textos().hoy.titulo).toBe('Produção de hoje');
    expect(locale()).toBe('pt-BR');
    expect(document.documentElement.lang).toBe('pt-BR');
  });

  it('guarda a escolha no aparelho', () => {
    trocarIdioma('pt-BR');
    expect(localStorage.getItem('don-paleteros.idioma')).toBe('pt-BR');

    trocarIdioma('es');
    expect(localStorage.getItem('don-paleteros.idioma')).toBe('es');
  });

  it('o botão mostra os dois idiomas por extenso e marca o escolhido', () => {
    TestBed.configureTestingModule({ imports: [TrocaDeIdioma] });
    const fixture: ComponentFixture<TrocaDeIdioma> = TestBed.createComponent(TrocaDeIdioma);
    fixture.detectChanges();
    const botoes = [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')];

    expect(botoes.map((b) => b.textContent?.trim())).toEqual(['Español', 'Português']);
    expect(botoes[0].getAttribute('aria-pressed')).toBe('true');

    botoes[1].click();
    fixture.detectChanges();

    expect(idioma()).toBe('pt-BR');
    expect(botoes[1].getAttribute('aria-pressed')).toBe('true');
    expect(botoes[0].getAttribute('aria-pressed')).toBe('false');
  });
});
