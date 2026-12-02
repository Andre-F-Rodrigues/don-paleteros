import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { forkJoin } from 'rxjs';
import { mensagemDeErro } from '../api/erros';
import { Fornecedor, Ingrediente, Produto } from '../api/modelos';
import { CampoDeBusca } from '../busca/campo-de-busca';
import { OpcaoDeBusca, filtrar } from '../busca/filtrar';
import { textos } from '../idioma/idioma';
import { CadastrosService } from './cadastros.service';

/**
 * Os fornecedores e os produtos de cada um: o produto liga o nome que vem no albarán
 * ("Base Frutta Natura") ao ingrediente da receita ("Base de fruta").
 */
@Component({
  selector: 'app-fornecedores',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, CampoDeBusca],
  template: `
    @let t = textos().proveedores;
    @let comum = textos().comum;
    <header>
      <h1>{{ t.titulo }}</h1>
      <p class="suave">{{ t.explicacao }}</p>
    </header>

    <div class="formularios">
      <section class="caixa">
        <h2>{{ t.novoFornecedor }}</h2>
        <form
          (ngSubmit)="criarFornecedor()"
          class="formulario"
          [formGroup]="formularioDoFornecedor"
        >
          <mat-form-field appearance="outline">
            <mat-label>{{ t.nombre }}</mat-label>
            <input
              matInput
              formControlName="nome"
              autocomplete="off"
              [attr.aria-label]="t.nombreDoFornecedor"
            />
          </mat-form-field>
          @if (erroDoFornecedor(); as mensagem) {
            <p class="erro" role="alert">{{ mensagem }}</p>
          }
          @if (fornecedorCriado(); as mensagem) {
            <p class="aviso-ok" role="status">✓ {{ mensagem }}</p>
          }
          <button mat-flat-button class="botao-grande largo" type="submit">
            {{ t.crearFornecedor }}
          </button>
        </form>
      </section>

      <section class="caixa">
        <h2>{{ t.novoProduto }}</h2>
        <form (ngSubmit)="criarProduto()" class="formulario" [formGroup]="formularioDoProduto">
          <app-campo-de-busca
            formControlName="fornecedorId"
            [rotulo]="t.proveedor"
            [rotuloAcessivel]="t.proveedorDoProduto"
            [opcoes]="opcoesDeFornecedor()"
          />
          <mat-form-field appearance="outline">
            <mat-label>{{ t.comoVieneNoAlbaran }}</mat-label>
            <input
              matInput
              formControlName="descricao"
              autocomplete="off"
              [attr.aria-label]="t.descripcionDoProduto"
            />
          </mat-form-field>
          <app-campo-de-busca
            formControlName="ingredienteId"
            [rotulo]="t.ingredienteDaReceta"
            [rotuloAcessivel]="t.ingredienteDoProduto"
            [opcoes]="opcoesDeIngrediente()"
            [glossario]="true"
          />
          @if (erroDoProduto(); as mensagem) {
            <p class="erro" role="alert">{{ mensagem }}</p>
          }
          @if (produtoCriado(); as mensagem) {
            <p class="aviso-ok" role="status">✓ {{ mensagem }}</p>
          }
          <button mat-flat-button class="botao-grande largo" type="submit">
            {{ t.crearProduto }}
          </button>
        </form>
      </section>
    </div>

    @if (erro(); as mensagem) {
      <p class="erro" role="alert">{{ mensagem }}</p>
    }

    <section class="lista">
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
      @for (grupo of grupos(); track grupo.fornecedor.id) {
        <article class="grupo" [attr.data-testid]="'fornecedor-' + grupo.fornecedor.id">
          <h3>{{ grupo.fornecedor.nome }}</h3>
          @if (grupo.produtos.length === 0) {
            <p class="suave">{{ t.semProdutos }}</p>
          }
          <ul>
            @for (p of grupo.produtos; track p.id) {
              <li>
                <span class="numero produto">{{ p.descricao }}</span>
                <span class="ingrediente"> → {{ nomeDoIngrediente(p.ingredienteId) }}</span>
              </li>
            }
          </ul>
        </article>
      } @empty {
        @if (busca().trim()) {
          <p class="suave" role="status">{{ t.nenhumPara(busca()) }}</p>
        }
      }
    </section>
  `,
  styles: `
    :host {
      display: block;
      max-width: 960px;
    }
    h1 {
      font-size: 1.75rem;
      margin: 0;
    }
    h2 {
      font-size: 1.25rem;
      margin: 0 0 12px;
    }
    h3 {
      font-size: 1.2rem;
      margin: 0 0 8px;
    }
    .suave {
      margin: 4px 0 16px;
      color: var(--dp-texto-suave);
    }
    .formularios {
      display: grid;
      gap: 16px;
      grid-template-columns: repeat(auto-fit, minmax(min(100%, 320px), 1fr));
      align-items: start;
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
    .largo {
      display: flex;
      width: 100%;
      margin-top: 4px;
    }
    .erro {
      margin: 4px 0;
    }
    .lista {
      margin-top: 28px;
      display: grid;
      gap: 10px;
    }
    .busca {
      width: 100%;
    }
    .grupo {
      padding: 14px 18px;
      border: 1.5px solid var(--dp-borda);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
    }
    .grupo .suave {
      margin: 0;
    }
    ul {
      list-style: none;
      margin: 0;
      padding: 0;
    }
    li {
      display: flex;
      flex-wrap: wrap;
      gap: 2px 10px;
      padding: 8px 0;
      border-bottom: 1px solid var(--dp-verde-claro);
    }
    li:last-child {
      border-bottom: 0;
    }
    .produto {
      font-size: 1rem;
    }
    .ingrediente {
      color: var(--dp-texto-suave);
    }
  `,
})
export class Fornecedores implements OnInit {
  protected readonly textos = textos;
  private readonly cadastros = inject(CadastrosService);

  protected readonly fornecedores = signal<Fornecedor[]>([]);
  protected readonly ingredientes = signal<Ingrediente[]>([]);

  protected readonly opcoesDeFornecedor = computed<OpcaoDeBusca[]>(() =>
    this.fornecedores().map((f) => ({ id: f.id, nome: f.nome })),
  );
  protected readonly opcoesDeIngrediente = computed<OpcaoDeBusca[]>(() =>
    this.ingredientes().map((i) => ({ id: i.id, nome: i.nome })),
  );
  private readonly produtos = signal<Produto[]>([]);
  protected readonly erro = signal<string | null>(null);
  protected readonly erroDoFornecedor = signal<string | null>(null);
  protected readonly erroDoProduto = signal<string | null>(null);
  protected readonly fornecedorCriado = signal<string | null>(null);
  protected readonly produtoCriado = signal<string | null>(null);
  protected readonly busca = signal('');

  protected readonly formularioDoFornecedor = new FormGroup({
    nome: new FormControl('', { nonNullable: true }),
  });
  protected readonly formularioDoProduto = new FormGroup({
    fornecedorId: new FormControl<number | null>(null),
    ingredienteId: new FormControl<number | null>(null),
    descricao: new FormControl('', { nonNullable: true }),
  });

  /**
   * Os fornecedores com os produtos; a busca acha pelo fornecedor, pelo produto ou pelo ingrediente (também em
   * português). Achando só pelo produto, o fornecedor aparece só com os produtos que bateram.
   */
  protected readonly grupos = computed(() => {
    const digitado = this.busca();
    return this.fornecedores()
      .map((fornecedor) => {
        const todos = this.produtos().filter((p) => p.fornecedorId === fornecedor.id);
        if (
          !digitado.trim() ||
          filtrar([{ id: fornecedor.id, nome: fornecedor.nome }], digitado, false).length > 0
        ) {
          return { fornecedor, produtos: todos };
        }
        const ids = new Set(
          filtrar(
            todos.map((p) => ({
              id: p.id,
              nome: p.descricao,
              detalhe: this.nomeDoIngrediente(p.ingredienteId),
            })),
            digitado,
            true,
          ).map((o) => o.id),
        );
        return { fornecedor, produtos: todos.filter((p) => ids.has(p.id)) };
      })
      .filter(
        (g) =>
          !digitado.trim() ||
          g.produtos.length > 0 ||
          filtrar([{ id: 0, nome: g.fornecedor.nome }], digitado, false).length > 0,
      );
  });

  ngOnInit(): void {
    this.carregar();
  }

  protected nomeDoIngrediente(id: number): string {
    return this.ingredientes().find((i) => i.id === id)?.nome ?? '';
  }

  protected criarFornecedor(): void {
    this.erroDoFornecedor.set(null);
    this.fornecedorCriado.set(null);
    this.cadastros.criarFornecedor(this.formularioDoFornecedor.getRawValue().nome).subscribe({
      next: (criado) => {
        this.fornecedorCriado.set(textos().proveedores.fornecedorCriado(criado.nome));
        this.formularioDoFornecedor.reset();
        this.carregar();
      },
      error: (erro: unknown) => this.erroDoFornecedor.set(mensagemDeErro(erro)),
    });
  }

  protected criarProduto(): void {
    const { fornecedorId, ingredienteId, descricao } = this.formularioDoProduto.getRawValue();
    if (fornecedorId === null || ingredienteId === null) {
      this.erroDoProduto.set(textos().proveedores.faltaFornecedorOuIngrediente);
      return;
    }

    this.erroDoProduto.set(null);
    this.produtoCriado.set(null);
    this.cadastros.criarProduto(fornecedorId, ingredienteId, descricao).subscribe({
      next: (criado) => {
        this.produtoCriado.set(textos().proveedores.produtoCriado(criado.descricao));
        // O próximo produto costuma ser do mesmo fornecedor.
        this.formularioDoProduto.patchValue({ ingredienteId: null, descricao: '' });
        this.carregar();
      },
      error: (erro: unknown) => this.erroDoProduto.set(mensagemDeErro(erro)),
    });
  }

  private carregar(): void {
    forkJoin({
      fornecedores: this.cadastros.fornecedores(),
      ingredientes: this.cadastros.ingredientes(),
      produtos: this.cadastros.produtos(),
    }).subscribe({
      next: ({ fornecedores, ingredientes, produtos }) => {
        this.fornecedores.set(fornecedores);
        this.ingredientes.set(ingredientes);
        this.produtos.set(produtos);
      },
      error: (erro: unknown) => this.erro.set(mensagemDeErro(erro)),
    });
  }
}
