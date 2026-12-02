import { Component, OnInit, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Observable } from 'rxjs';
import { mensagemDeErro } from '../api/erros';
import { Perfil, Usuario } from '../api/modelos';
import { SessaoService } from '../sessao/sessao.service';
import { CampoDeSenha } from '../comum/campo-de-senha';
import { textos } from '../idioma/idioma';
import { UsuariosService } from './usuarios.service';

/** Uma ação que pede confirmação antes, na própria linha do usuário. */
type Confirmacao = { usuarioId: number; acao: 'desativar' | 'senha' };

/**
 * Quem usa o app. O admin cria as contas, troca o perfil, desativa quem sai (ninguém é apagado) e gera uma
 * senha provisória para quem esqueceu a sua: o app não manda email, e a senha é entregue em mão.
 */
@Component({
  selector: 'app-usuarios',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, CampoDeSenha],
  template: `
    @let t = textos().usuarios;
    @let comum = textos().comum;
    <header>
      <h1>{{ t.titulo }}</h1>
      <p class="suave">{{ t.explicacao }}</p>
    </header>

    <section class="caixa">
      <h2>{{ t.novo }}</h2>
      <form (ngSubmit)="criar()" class="formulario" [formGroup]="formulario">
        <div class="lado-a-lado">
          <mat-form-field appearance="outline">
            <mat-label>{{ t.nombre }}</mat-label>
            <input
              matInput
              formControlName="nome"
              autocomplete="off"
              [attr.aria-label]="t.nombre"
            />
          </mat-form-field>
          <mat-form-field appearance="outline">
            <mat-label>{{ t.correo }}</mat-label>
            <input
              matInput
              type="email"
              inputmode="email"
              formControlName="email"
              autocomplete="off"
              autocapitalize="off"
              [attr.aria-label]="t.correo"
            />
          </mat-form-field>
        </div>
        <mat-form-field appearance="outline">
          <mat-label>{{ t.perfil }}</mat-label>
          <select matNativeControl formControlName="perfil" [attr.aria-label]="t.perfil">
            <option value="Producao">{{ t.perfilProducao }}</option>
            <option value="Admin">{{ t.perfilAdmin }}</option>
          </select>
        </mat-form-field>
        <app-campo-de-senha
          formControlName="senha"
          [rotulo]="t.contrasenaInicial"
          autocomplete="new-password"
          [dica]="t.dicaContrasenaInicial"
        />
        @if (erroDoFormulario(); as mensagem) {
          <p class="erro" role="alert">{{ mensagem }}</p>
        }
        @if (criado(); as mensagem) {
          <p class="aviso-ok" role="status">✓ {{ mensagem }}</p>
        }
        <button mat-flat-button class="botao-grande largo" type="submit" [disabled]="enviando()">
          {{ t.crear }}
        </button>
      </form>
    </section>

    @if (erro(); as mensagem) {
      <p class="erro" role="alert">{{ mensagem }}</p>
    }

    <h2 class="titulo-lista">{{ t.usuarios }}</h2>
    <ul class="lista">
      @for (u of usuarios(); track u.id) {
        <li class="usuario" [class.inativo]="!u.ativo" [attr.data-testid]="'usuario-' + u.id">
          <div>
            <strong class="nome">{{ u.nome }}</strong>
            @if (u.id === meuId()) {
              <span class="suave">{{ t.usted }}</span>
            }
            <div class="suave detalhe">
              {{ u.email }} · {{ nomeDoPerfil(u.perfil) }}{{ u.ativo ? '' : t.desactivado }}
            </div>
          </div>

          @if (senhaGerada(); as gerada) {
            @if (gerada.usuarioId === u.id) {
              <!-- A senha nova, grande e em letra que não confunde (l/I/1, O/0): é ditada ou copiada à mão. -->
              <div class="senha" role="status">
                <p>{{ t.contrasenaProvisional(u.nome) }}</p>
                <p class="numero codigo" data-testid="senha-provisoria">{{ gerada.senha }}</p>
                <p class="suave">{{ t.entreguela }}</p>
                <button
                  mat-flat-button
                  class="botao-grande"
                  type="button"
                  (click)="senhaGerada.set(null)"
                >
                  {{ t.yaAnotada }}
                </button>
              </div>
            }
          }

          @switch (confirmacaoDe(u.id)) {
            @case ('desativar') {
              <div class="confirmar">
                <p class="pergunta">{{ t.confirmarDesativar(u.nome) }}</p>
                <div class="acoes">
                  <button mat-flat-button class="botao-grande" type="button" (click)="desativar(u)">
                    {{ t.siDesactivar }}
                  </button>
                  <button
                    mat-stroked-button
                    class="botao-grande"
                    type="button"
                    (click)="confirmando.set(null)"
                  >
                    {{ comum.cancelar }}
                  </button>
                </div>
              </div>
            }
            @case ('senha') {
              <div class="confirmar">
                <p class="pergunta">{{ t.confirmarSenha(u.nome) }}</p>
                <div class="acoes">
                  <button
                    mat-flat-button
                    class="botao-grande"
                    type="button"
                    (click)="gerarSenha(u)"
                  >
                    {{ t.siCrear }}
                  </button>
                  <button
                    mat-stroked-button
                    class="botao-grande"
                    type="button"
                    (click)="confirmando.set(null)"
                  >
                    {{ comum.cancelar }}
                  </button>
                </div>
              </div>
            }
            @default {
              <div class="acoes">
                @if (u.ativo) {
                  <button mat-stroked-button type="button" (click)="trocarPerfil(u)">
                    {{ u.perfil === 'Admin' ? t.pasarAProducao : t.hacerAdmin }}
                  </button>
                  <button mat-stroked-button type="button" (click)="confirmar(u, 'senha')">
                    {{ t.novaSenha }}
                  </button>
                  <button
                    mat-stroked-button
                    type="button"
                    class="perigo"
                    (click)="confirmar(u, 'desativar')"
                  >
                    {{ t.desactivar }}
                  </button>
                } @else {
                  <button mat-flat-button type="button" (click)="reativar(u)">
                    {{ t.reactivar }}
                  </button>
                }
              </div>
            }
          }
          @if (erroDaLinha()?.usuarioId === u.id) {
            <p class="erro" role="alert">{{ erroDaLinha()?.mensagem }}</p>
          }
        </li>
      }
    </ul>
  `,
  styles: `
    :host {
      display: block;
      max-width: 860px;
    }
    h1 {
      font-size: 1.75rem;
      margin: 0;
    }
    h2 {
      font-size: 1.25rem;
      margin: 0 0 12px;
    }
    .suave {
      margin: 4px 0 16px;
      color: var(--dp-texto-suave);
    }
    .caixa {
      padding: 16px 20px;
      border: 1.5px solid var(--dp-borda);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
    }
    .formulario {
      display: grid;
      gap: 4px;
    }
    .lado-a-lado {
      display: flex;
      flex-wrap: wrap;
      gap: 0 12px;
    }
    .lado-a-lado > * {
      flex: 1 1 240px;
    }
    .largo {
      display: flex;
      width: 100%;
      margin-top: 8px;
    }
    .erro {
      margin: 6px 0 0;
    }
    .titulo-lista {
      margin-top: 28px;
    }
    .lista {
      list-style: none;
      padding: 0;
      margin: 0;
      display: grid;
      gap: 10px;
    }
    .usuario {
      display: grid;
      gap: 10px;
      padding: 14px 18px;
      border: 1.5px solid var(--dp-borda);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
    }
    .usuario.inativo {
      background: transparent;
      border-style: dashed;
    }
    .nome {
      font-size: 1.15rem;
    }
    .detalhe {
      margin: 2px 0 0;
      overflow-wrap: anywhere;
    }
    .acoes {
      display: flex;
      flex-wrap: wrap;
      gap: 10px;
    }
    .acoes .mat-mdc-button-base {
      min-height: 48px;
    }
    .perigo {
      color: var(--dp-fresa);
    }
    .confirmar {
      padding: 12px 14px;
      border: 2px solid var(--dp-fresa);
      border-radius: 12px;
      background: var(--dp-fresa-fundo);
    }
    .pergunta {
      margin: 0 0 10px;
      color: var(--dp-fresa);
      font-weight: 700;
    }
    .senha {
      padding: 14px 16px;
      border: 2px solid var(--dp-madeira);
      border-radius: 12px;
      background: #fbf5ec;
    }
    .senha p {
      margin: 0 0 6px;
    }
    .codigo {
      font-size: 1.75rem;
      letter-spacing: 0.06em;
      color: var(--dp-verde);
      overflow-wrap: anywhere;
    }
  `,
})
export class Usuarios implements OnInit {
  protected readonly textos = textos;
  private readonly servico = inject(UsuariosService);
  private readonly sessao = inject(SessaoService);

  protected readonly usuarios = signal<Usuario[]>([]);
  protected readonly erro = signal<string | null>(null);
  protected readonly erroDoFormulario = signal<string | null>(null);
  protected readonly criado = signal<string | null>(null);
  protected readonly erroDaLinha = signal<{ usuarioId: number; mensagem: string } | null>(null);
  protected readonly enviando = signal(false);
  protected readonly confirmando = signal<Confirmacao | null>(null);
  protected readonly senhaGerada = signal<{ usuarioId: number; senha: string } | null>(null);

  protected readonly formulario = new FormGroup({
    nome: new FormControl('', { nonNullable: true }),
    email: new FormControl('', { nonNullable: true }),
    perfil: new FormControl<Perfil>('Producao', { nonNullable: true }),
    senha: new FormControl('', { nonNullable: true }),
  });

  /** A própria linha aparece marcada: desativar a si mesmo tira o admin da tela na hora. */
  protected meuId(): number | null {
    const email = this.sessao.usuario()?.email.toLowerCase();
    return this.usuarios().find((u) => u.email.toLowerCase() === email)?.id ?? null;
  }

  ngOnInit(): void {
    this.carregar();
  }

  protected nomeDoPerfil(perfil: Perfil): string {
    return textos().comum.perfis[perfil] ?? perfil;
  }

  protected criar(): void {
    this.erroDoFormulario.set(null);
    this.erroDaLinha.set(null);
    this.criado.set(null);
    this.enviando.set(true);
    this.servico.criar(this.formulario.getRawValue()).subscribe({
      next: (criado) => {
        this.enviando.set(false);
        this.criado.set(textos().usuarios.criado(criado.nome));
        this.formulario.reset();
        this.carregar();
      },
      error: (erro: unknown) => {
        this.enviando.set(false);
        this.erroDoFormulario.set(mensagemDeErro(erro));
      },
    });
  }

  protected confirmacaoDe(usuarioId: number): Confirmacao['acao'] | null {
    const c = this.confirmando();
    return c?.usuarioId === usuarioId ? c.acao : null;
  }

  protected confirmar(usuario: Usuario, acao: Confirmacao['acao']): void {
    this.erroDaLinha.set(null);
    this.confirmando.set({ usuarioId: usuario.id, acao });
  }

  protected trocarPerfil(usuario: Usuario): void {
    this.executar(
      usuario,
      this.servico.definirPerfil(usuario.id, usuario.perfil === 'Admin' ? 'Producao' : 'Admin'),
    );
  }

  protected desativar(usuario: Usuario): void {
    this.executar(usuario, this.servico.desativar(usuario.id));
  }

  protected reativar(usuario: Usuario): void {
    this.executar(usuario, this.servico.reativar(usuario.id));
  }

  protected gerarSenha(usuario: Usuario): void {
    this.confirmando.set(null);
    this.erroDaLinha.set(null);
    this.servico.gerarSenhaProvisoria(usuario.id).subscribe({
      next: (senha) => this.senhaGerada.set({ usuarioId: usuario.id, senha }),
      error: (erro: unknown) =>
        this.erroDaLinha.set({ usuarioId: usuario.id, mensagem: mensagemDeErro(erro) }),
    });
  }

  private executar(usuario: Usuario, acao: Observable<Usuario>): void {
    this.confirmando.set(null);
    this.erroDaLinha.set(null);
    acao.subscribe({
      next: () => this.carregar(),
      error: (erro: unknown) =>
        this.erroDaLinha.set({ usuarioId: usuario.id, mensagem: mensagemDeErro(erro) }),
    });
  }

  private carregar(): void {
    this.servico.listar().subscribe({
      next: (usuarios) => this.usuarios.set(usuarios),
      error: (erro: unknown) => this.erro.set(mensagemDeErro(erro)),
    });
  }
}
