import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSlideToggleChange, MatSlideToggleModule } from '@angular/material/slide-toggle';
import { mensagemDeErro } from '../api/erros';
import { Ingrediente, TipoIngrediente, Unidade } from '../api/modelos';
import { filtrar } from '../busca/filtrar';
import { textos } from '../idioma/idioma';
import { CadastrosService } from './cadastros.service';

/**
 * Os ingredientes como a receita os chama. "Exige lote" desligado é para o que às vezes vem
 * sem lote (agua, melancia do mercado, sal); palito e embalagem são "material del día".
 */
@Component({
  selector: 'app-ingredientes',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatSlideToggleModule,
  ],
  template: `
    @let t = textos().ingredientes;
    @let comum = textos().comum;
    <header>
      <h1>{{ t.titulo }}</h1>
      <p class="suave">{{ t.explicacao }}</p>
    </header>

    <section class="caixa">
      <h2>{{ t.novo }}</h2>
      <form [formGroup]="formulario" (ngSubmit)="criar()" class="formulario">
        <mat-form-field appearance="outline">
          <mat-label>{{ t.nombre }}</mat-label>
          <input
            matInput
            formControlName="nome"
            autocomplete="off"
            [attr.aria-label]="t.nombreDoIngrediente"
          />
        </mat-form-field>
        <div class="lado-a-lado">
          <mat-form-field appearance="outline">
            <mat-label>{{ t.unidad }}</mat-label>
            <select matNativeControl formControlName="unidade" [attr.aria-label]="t.unidad">
              @for (u of unidades; track u) {
                <option [ngValue]="u">{{ comum.unidades[u] }}</option>
              }
            </select>
          </mat-form-field>
          <mat-form-field appearance="outline">
            <mat-label>{{ t.tipo }}</mat-label>
            <select matNativeControl formControlName="tipo" [attr.aria-label]="t.tipo">
              @for (tipo of tipos; track tipo) {
                <option [ngValue]="tipo">{{ comum.tiposDeIngrediente[tipo] }}</option>
              }
            </select>
          </mat-form-field>
        </div>
        <mat-checkbox formControlName="exigeLote">{{ t.exigeLote }}</mat-checkbox>
        @if (erroAoCriar(); as mensagem) {
          <p class="erro" role="alert">{{ mensagem }}</p>
        }
        @if (criado(); as mensagem) {
          <p class="aviso-ok" role="status">✓ {{ mensagem }}</p>
        }
        <button mat-flat-button class="botao-grande largo" type="submit">{{ t.crear }}</button>
      </form>
    </section>

    @if (erro(); as mensagem) {
      <p class="erro" role="alert">{{ mensagem }}</p>
    }

    <section class="lista">
      <h2>{{ t.titulo }}</h2>
      <mat-form-field appearance="outline" class="busca">
        <mat-label>{{ t.buscar }}</mat-label>
        <input
          matInput
          type="search"
          autocomplete="off"
          [attr.aria-label]="t.buscar"
          [placeholder]="comum.busca.digite"
          [value]="busca()"
          (input)="busca.set($any($event.target).value)"
        />
      </mat-form-field>
      <div class="cartoes">
        @for (i of filtrados(); track i.id) {
          <div class="cartao" [attr.data-testid]="'ingrediente-' + i.id">
            <div>
              <strong>{{ i.nome }}</strong>
              <div class="detalhe">
                {{ comum.unidades[i.unidade] }} · {{ comum.tiposDeIngrediente[i.tipo] }}
              </div>
            </div>
            <mat-slide-toggle [checked]="i.exigeLote" (change)="definirExigeLote(i, $event)">{{
              t.exigeLote
            }}</mat-slide-toggle>
          </div>
        } @empty {
          @if (busca().trim()) {
            <p class="suave" role="status">{{ t.nenhumPara(busca()) }}</p>
          }
        }
      </div>
    </section>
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
      flex: 1 1 220px;
    }
    .largo {
      display: flex;
      width: 100%;
      margin-top: 8px;
    }
    .erro {
      margin: 4px 0;
    }
    .lista {
      margin-top: 28px;
    }
    .busca {
      width: 100%;
    }
    .cartoes {
      display: grid;
      gap: 10px;
    }
    .cartao {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 10px 16px;
      min-height: 64px;
      padding: 10px 16px;
      border: 1.5px solid var(--dp-borda);
      border-radius: 12px;
      background: var(--dp-branco);
    }
    .cartao strong {
      font-size: 1.15rem;
    }
    .detalhe {
      color: var(--dp-texto-suave);
      font-size: 0.95rem;
    }
  `,
})
export class Ingredientes implements OnInit {
  private readonly cadastros = inject(CadastrosService);

  protected readonly unidades: Unidade[] = ['Grama', 'Mililitro', 'Unidade'];
  protected readonly tipos: TipoIngrediente[] = ['Receita', 'MaterialDoDia'];
  protected readonly textos = textos;

  protected readonly ingredientes = signal<Ingrediente[]>([]);
  protected readonly erro = signal<string | null>(null);
  protected readonly erroAoCriar = signal<string | null>(null);
  protected readonly criado = signal<string | null>(null);
  protected readonly busca = signal('');

  /** Busca também pelo português ("leite" acha os de leche). */
  protected readonly filtrados = computed(() => {
    const ids = new Set(
      filtrar(
        this.ingredientes().map((i) => ({ id: i.id, nome: i.nome })),
        this.busca(),
        true,
      ).map((o) => o.id),
    );
    return this.ingredientes().filter((i) => ids.has(i.id));
  });

  protected readonly formulario = new FormGroup({
    nome: new FormControl('', { nonNullable: true }),
    unidade: new FormControl<Unidade>('Grama', { nonNullable: true }),
    tipo: new FormControl<TipoIngrediente>('Receita', { nonNullable: true }),
    exigeLote: new FormControl(true, { nonNullable: true }),
  });

  ngOnInit(): void {
    this.carregar();
  }

  protected criar(): void {
    const { nome, unidade, tipo, exigeLote } = this.formulario.getRawValue();
    this.erroAoCriar.set(null);
    this.criado.set(null);
    this.cadastros.criarIngrediente(nome, unidade, exigeLote, tipo).subscribe({
      next: (criado) => {
        this.criado.set(textos().ingredientes.criado(criado.nome));
        this.formulario.reset();
        this.carregar();
      },
      error: (erro: unknown) => this.erroAoCriar.set(mensagemDeErro(erro)),
    });
  }

  protected definirExigeLote(ingrediente: Ingrediente, evento: MatSlideToggleChange): void {
    this.erro.set(null);
    this.cadastros.definirExigeLote(ingrediente.id, evento.checked).subscribe({
      next: (atualizado) =>
        this.ingredientes.update((lista) =>
          lista.map((i) => (i.id === atualizado.id ? atualizado : i)),
        ),
      error: (erro: unknown) => {
        // Volta o interruptor para o que a API tem.
        evento.source.checked = ingrediente.exigeLote;
        this.erro.set(mensagemDeErro(erro));
      },
    });
  }

  private carregar(): void {
    this.cadastros.ingredientes().subscribe({
      next: (lista) => this.ingredientes.set(lista),
      error: (erro: unknown) => this.erro.set(mensagemDeErro(erro)),
    });
  }
}
