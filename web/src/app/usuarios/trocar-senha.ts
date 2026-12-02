import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { mensagemDeErro } from '../api/erros';
import { CampoDeSenha } from '../comum/campo-de-senha';
import { textos } from '../idioma/idioma';
import { UsuariosService } from './usuarios.service';

/** Cada um troca a própria senha. O tablet continua logado; os outros aparelhos da pessoa saem. */
@Component({
  selector: 'app-trocar-senha',
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, CampoDeSenha],
  template: `
    @let t = textos().contrasena;
    <h1>{{ t.titulo }}</h1>
    @if (trocada()) {
      <p class="aviso-ok" role="status">✓ {{ t.trocada }}</p>
      <a mat-flat-button class="botao-grande voltar" routerLink="/">{{ t.volverAProducao }}</a>
    } @else {
      <form (ngSubmit)="trocar()" class="caixa formulario" [formGroup]="formulario">
        <app-campo-de-senha
          formControlName="atual"
          [rotulo]="t.atual"
          autocomplete="current-password"
        />
        <app-campo-de-senha
          formControlName="nova"
          [rotulo]="t.nova"
          autocomplete="new-password"
          [dica]="t.dicaNova"
        />
        <app-campo-de-senha
          formControlName="repetida"
          [rotulo]="t.repetida"
          autocomplete="new-password"
        />
        @if (erro(); as mensagem) {
          <p class="erro" role="alert">{{ mensagem }}</p>
        }
        <button mat-flat-button class="botao-grande largo" type="submit" [disabled]="enviando()">
          {{ t.trocar }}
        </button>
      </form>
    }
  `,
  styles: `
    :host {
      display: block;
      max-width: 520px;
    }
    h1 {
      font-size: 1.75rem;
      margin: 0 0 16px;
    }
    .caixa {
      padding: 20px;
      border: 1.5px solid var(--dp-borda);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
    }
    .formulario {
      display: grid;
      gap: 10px;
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
export class TrocarSenha {
  protected readonly textos = textos;
  private readonly servico = inject(UsuariosService);

  protected readonly erro = signal<string | null>(null);
  protected readonly enviando = signal(false);
  protected readonly trocada = signal(false);

  protected readonly formulario = new FormGroup({
    atual: new FormControl('', { nonNullable: true }),
    nova: new FormControl('', { nonNullable: true }),
    repetida: new FormControl('', { nonNullable: true }),
  });

  protected trocar(): void {
    const { atual, nova, repetida } = this.formulario.getRawValue();
    if (nova !== repetida) {
      // Conferido aqui: a API só recebe a nova uma vez.
      this.erro.set(textos().contrasena.naoCoincidem);
      return;
    }

    this.erro.set(null);
    this.enviando.set(true);
    this.servico.trocarMinhaSenha(atual, nova).subscribe({
      next: () => {
        this.enviando.set(false);
        this.formulario.reset();
        this.trocada.set(true);
      },
      error: (erro: unknown) => {
        this.enviando.set(false);
        this.erro.set(mensagemDeErro(erro));
      },
    });
  }
}
