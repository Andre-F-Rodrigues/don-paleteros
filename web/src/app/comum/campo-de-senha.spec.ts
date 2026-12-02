import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { trocarIdioma } from '../idioma/idioma';
import { CampoDeSenha } from './campo-de-senha';

@Component({
  imports: [CampoDeSenha, ReactiveFormsModule],
  template: `<app-campo-de-senha [formControl]="senha" rotulo="Contraseña" />`,
})
class Tela {
  readonly senha = new FormControl('', { nonNullable: true });
}

describe('CampoDeSenha', () => {
  let fixture: ComponentFixture<Tela>;
  const campo = (): HTMLInputElement =>
    (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>(
      'input[aria-label="Contraseña"]',
    )!;
  const botao = (): HTMLButtonElement =>
    (fixture.nativeElement as HTMLElement).querySelector('button.mostrar')!;

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [Tela] });
    fixture = TestBed.createComponent(Tela);
    fixture.detectChanges();
  });

  afterEach(() => trocarIdioma('es'));

  it('começa escondida e "Mostrar" deixa ver o que foi digitado', () => {
    expect(campo().type).toBe('password');
    expect(botao().textContent?.trim()).toBe('Mostrar');

    botao().click();
    fixture.detectChanges();

    expect(campo().type).toBe('text');
    expect(botao().textContent?.trim()).toBe('Ocultar');
    expect(botao().getAttribute('aria-pressed')).toBe('true');
  });

  it('o que se digita vai para o formulário, e o formulário preenche o campo', () => {
    campo().value = 'una frase larga';
    campo().dispatchEvent(new Event('input'));
    expect(fixture.componentInstance.senha.value).toBe('una frase larga');

    fixture.componentInstance.senha.setValue('');
    fixture.detectChanges();
    expect(campo().value).toBe('');
  });

  it('o botão fala o idioma escolhido', () => {
    trocarIdioma('pt-BR');
    fixture.detectChanges();

    expect(botao().getAttribute('aria-label')).toBe('Mostrar a senha');
  });
});
