import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { trocarIdioma } from '../idioma/idioma';
import { abrirBusca, escolherNaBusca, opcoesDaBusca, textoDaBusca } from './busca.spec-helper';
import { CampoDeBusca } from './campo-de-busca';
import { OpcaoDeBusca } from './filtrar';

@Component({
  imports: [CampoDeBusca, ReactiveFormsModule],
  template: `<app-campo-de-busca
    [formControl]="controle"
    rotulo="Ingrediente"
    [opcoes]="opcoes()"
    [glossario]="true"
  />`,
})
class Tela {
  readonly controle = new FormControl<number | null>(null);
  readonly opcoes = signal<OpcaoDeBusca[]>([
    { id: 1, nome: 'Azúcar' },
    { id: 2, nome: 'Fresa' },
    { id: 3, nome: 'Leche en polvo' },
  ]);
}

describe('CampoDeBusca', () => {
  let fixture: ComponentFixture<Tela>;
  const raiz = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const detectar = (): void => fixture.detectChanges();
  const entrada = (): HTMLInputElement =>
    raiz().querySelector<HTMLInputElement>('input[role="combobox"]')!;

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [Tela] });
    fixture = TestBed.createComponent(Tela);
    detectar();
  });

  afterEach(() => trocarIdioma('es'));

  it('ao tocar, abre a lista inteira', () => {
    abrirBusca(raiz(), detectar, 'Ingrediente');

    expect(opcoesDaBusca(raiz(), 'Ingrediente')).toEqual(['Azúcar', 'Fresa', 'Leche en polvo']);
    expect(entrada().getAttribute('aria-expanded')).toBe('true');
  });

  it('escolher põe o id no formulário e o nome no campo', () => {
    escolherNaBusca(raiz(), detectar, 'Ingrediente', 'Fresa');

    expect(fixture.componentInstance.controle.value).toBe(2);
    expect(textoDaBusca(raiz(), 'Ingrediente')).toBe('Fresa');
    expect(raiz().querySelector('[role="listbox"]')).toBeNull();
  });

  it('digitar em português filtra pelo glossário', () => {
    abrirBusca(raiz(), detectar, 'Ingrediente', 'morango');

    expect(opcoesDaBusca(raiz(), 'Ingrediente')).toEqual(['Fresa']);
  });

  it('sem resultado, diz o que foi digitado, no idioma escolhido', () => {
    abrirBusca(raiz(), detectar, 'Ingrediente', 'chocolate');
    expect(raiz().querySelector('li.vazio')?.textContent).toContain(
      'Ningún resultado para «chocolate»',
    );

    trocarIdioma('pt-BR');
    detectar();
    expect(raiz().querySelector('li.vazio')?.textContent).toContain(
      'Nenhum resultado para «chocolate»',
    );
    expect(entrada().placeholder).toBe('Digite para buscar');
  });

  it('texto solto não vale: sair sem escolher volta ao que estava', () => {
    escolherNaBusca(raiz(), detectar, 'Ingrediente', 'Fresa');
    abrirBusca(raiz(), detectar, 'Ingrediente', 'qualquer coisa');

    entrada().dispatchEvent(new Event('blur'));
    detectar();

    expect(textoDaBusca(raiz(), 'Ingrediente')).toBe('Fresa');
    expect(fixture.componentInstance.controle.value).toBe(2);
  });

  it('sair com o nome exato digitado (sem acento) escolhe essa opção', () => {
    abrirBusca(raiz(), detectar, 'Ingrediente', 'azucar');

    entrada().dispatchEvent(new Event('blur'));
    detectar();

    expect(fixture.componentInstance.controle.value).toBe(1);
    expect(textoDaBusca(raiz(), 'Ingrediente')).toBe('Azúcar');
  });

  it('pelo teclado: seta para baixo e Enter escolhem, sem enviar o formulário', () => {
    abrirBusca(raiz(), detectar, 'Ingrediente', 'le');
    const enter = new KeyboardEvent('keydown', { key: 'Enter', cancelable: true });

    entrada().dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown' }));
    detectar();
    entrada().dispatchEvent(enter);
    detectar();

    expect(enter.defaultPrevented).toBe(true);
    expect(fixture.componentInstance.controle.value).not.toBeNull();
  });

  it('valor posto pelo formulário antes das opções chegarem mostra o nome quando elas chegam', () => {
    fixture.componentInstance.opcoes.set([]);
    fixture.componentInstance.controle.setValue(3);
    detectar();
    expect(textoDaBusca(raiz(), 'Ingrediente')).toBe('');

    fixture.componentInstance.opcoes.set([{ id: 3, nome: 'Leche en polvo' }]);
    detectar();

    expect(textoDaBusca(raiz(), 'Ingrediente')).toBe('Leche en polvo');
  });

  it('limpar pelo formulário (reset) apaga o campo', () => {
    escolherNaBusca(raiz(), detectar, 'Ingrediente', 'Fresa');

    fixture.componentInstance.controle.reset();
    detectar();

    expect(textoDaBusca(raiz(), 'Ingrediente')).toBe('');
  });
});
