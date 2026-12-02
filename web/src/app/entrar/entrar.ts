import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router } from '@angular/router';
import { mensagemDeErro } from '../api/erros';
import { CampoDeSenha } from '../comum/campo-de-senha';
import { textos } from '../idioma/idioma';
import { TrocaDeIdioma } from '../idioma/troca-de-idioma';
import { SessaoService } from '../sessao/sessao.service';

/**
 * Entrar: a marca em cima, na faixa verde da barra do app (quem entra já reconhece onde está), o idioma ao lado,
 * e só dois campos grandes. A senha tem "Mostrar".
 */
@Component({
  selector: 'app-entrar',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    CampoDeSenha,
    TrocaDeIdioma,
  ],
  template: `
    @let t = textos().entrar;
    <main class="pagina">
      <header class="faixa">
        <div class="idioma"><app-troca-de-idioma [escura]="true" /></div>
        <p class="marca">Don Paleteros</p>
        <p class="subtitulo">{{ t.subtitulo }}</p>
      </header>

      <form [formGroup]="formulario" (ngSubmit)="entrar()" class="formulario">
        <mat-form-field appearance="outline">
          <mat-label>{{ t.email }}</mat-label>
          <input
            matInput
            formControlName="email"
            type="email"
            inputmode="email"
            autocomplete="username"
            autocapitalize="off"
            spellcheck="false"
          />
        </mat-form-field>
        <app-campo-de-senha
          formControlName="senha"
          [rotulo]="t.contrasena"
          autocomplete="current-password"
        />
        @if (erro(); as mensagem) {
          <p class="erro" role="alert">{{ mensagem }}</p>
        }
        <button mat-flat-button class="botao-grande largo" type="submit" [disabled]="enviando()">
          {{ enviando() ? t.entrando : t.entrar }}
        </button>
      </form>
    </main>
  `,
  styles: `
    .pagina {
      min-height: 100vh;
      display: flex;
      flex-direction: column;
      align-items: center;
      background: var(--dp-gelo);
    }
    .faixa {
      width: 100%;
      box-sizing: border-box;
      padding: 16px 16px 40px;
      background: var(--dp-verde);
      color: var(--dp-branco);
      text-align: center;
    }
    .idioma {
      display: flex;
      justify-content: flex-end;
      max-width: 440px;
      margin: 0 auto 24px;
    }
    .marca {
      margin: 0;
      font-size: 2.5rem;
      font-weight: 700;
      line-height: 1.1;
      color: var(--dp-madeira);
    }
    .subtitulo {
      margin: 6px 0 0;
      font-size: 1.15rem;
      color: rgb(255 255 255 / 0.85);
    }
    .formulario {
      width: min(440px, 100%);
      box-sizing: border-box;
      margin-top: -20px;
      padding: 24px 20px;
      display: grid;
      gap: 6px;
      border: 1.5px solid var(--dp-borda);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
    }
    .largo {
      display: flex;
      width: 100%;
      margin-top: 6px;
    }
    .erro {
      margin: 0 0 6px;
    }
    @media (min-width: 600px) {
      .faixa {
        padding-bottom: 56px;
      }
      .formulario {
        margin-top: -32px;
        padding: 32px 28px;
      }
    }
  `,
})
export class Entrar {
  protected readonly textos = textos;
  private readonly sessao = inject(SessaoService);
  private readonly router = inject(Router);

  protected readonly formulario = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    senha: ['', Validators.required],
  });

  protected readonly enviando = signal(false);
  protected readonly erro = signal<string | null>(null);

  protected entrar(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      this.erro.set(textos().entrar.faltaDados);
      return;
    }

    const { email, senha } = this.formulario.getRawValue();
    this.enviando.set(true);
    this.erro.set(null);
    this.sessao.entrar(email, senha).subscribe({
      next: () => void this.router.navigate(['/']),
      error: (erro: unknown) => {
        this.erro.set(mensagemDeErro(erro));
        this.enviando.set(false);
      },
    });
  }
}
