import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { forkJoin } from 'rxjs';
import { mensagemDeErro } from '../api/erros';
import { Fornecedor, Ingrediente, LoteDisponivel, Produto, Validade } from '../api/modelos';
import { ProducaoService } from '../producao/producao.service';
import { CampoDeBusca } from '../busca/campo-de-busca';
import { OpcaoDeBusca } from '../busca/filtrar';
import { textos } from '../idioma/idioma';
import { CadastrosService } from './cadastros.service';

/**
 * Para quem está com o albarán na mão: o lote de cada produto que chegou e, embaixo, o
 * "se acabó" dos lotes que terminaram. Serve para a produção também, que é quem recebe a entrega.
 */
@Component({
  selector: 'app-entrada',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
    CampoDeBusca,
  ],
  template: `
    @let t = textos().entradaMercancia;
    @let comum = textos().comum;
    @if (carregando()) {
      <div class="centro"><mat-spinner diameter="48" [attr.aria-label]="comum.cargando" /></div>
    } @else if (erro(); as mensagem) {
      <p class="erro" role="alert">{{ mensagem }}</p>
    } @else {
      <header>
        <h1>{{ t.titulo }}</h1>
        <p class="suave">{{ t.explicacao }}</p>
      </header>

      <form [formGroup]="formulario" (ngSubmit)="registrar()" class="caixa formulario">
        <app-campo-de-busca
          formControlName="fornecedorId"
          [rotulo]="t.proveedor"
          [opcoes]="opcoesDeFornecedor()"
        />

        @if (fornecedorEscolhido() !== null && produtosDoFornecedor().length === 0) {
          <p class="aviso" role="status">{{ t.semProdutos }}</p>
        }
        <app-campo-de-busca
          formControlName="produtoId"
          [rotulo]="t.producto"
          [opcoes]="opcoesDeProduto()"
          [glossario]="true"
        />

        <mat-form-field appearance="outline">
          <mat-label>{{ t.lote }}</mat-label>
          <input
            matInput
            class="numero"
            formControlName="codigo"
            autocomplete="off"
            autocapitalize="characters"
            spellcheck="false"
            [attr.aria-label]="t.lote"
          />
          <mat-hint>{{ t.dicaLote }}</mat-hint>
        </mat-form-field>

        <!-- A caducidad como vem na caixa: com dia ou só mês e ano. Dois botões grandes, e não uma caixinha. -->
        <fieldset class="validade">
          <legend>{{ t.caducidad }}</legend>
          <div class="tipo" role="group" [attr.aria-label]="t.tipoDeCaducidad">
            <button type="button" [attr.aria-pressed]="!soMesEAno()" (click)="usarSoMesEAno(false)">
              {{ t.fechaCompleta }}
            </button>
            <button type="button" [attr.aria-pressed]="soMesEAno()" (click)="usarSoMesEAno(true)">
              {{ t.soMesEAno }}
            </button>
          </div>

          @if (soMesEAno()) {
            <div class="meses" role="group" [attr.aria-label]="t.mesDeCaducidad">
              @for (nome of comum.mesesCurtos; track $index) {
                <button
                  type="button"
                  class="mes"
                  [attr.aria-pressed]="mesEscolhido() === $index + 1"
                  [attr.aria-label]="comum.meses[$index]"
                  (click)="formulario.controls.mes.setValue($index + 1)"
                >
                  {{ nome }}
                </button>
              }
            </div>
            <div class="ano" role="group" [attr.aria-label]="t.anoDeCaducidad">
              <button
                mat-stroked-button
                type="button"
                class="passo"
                [attr.aria-label]="t.anoMenos"
                (click)="mudarAno(-1)"
              >
                −
              </button>
              <strong class="numero" data-testid="ano" aria-live="polite">{{
                formulario.controls.ano.value
              }}</strong>
              <button
                mat-stroked-button
                type="button"
                class="passo"
                [attr.aria-label]="t.anoMas"
                (click)="mudarAno(1)"
              >
                +
              </button>
            </div>
          } @else {
            <mat-form-field appearance="outline" class="data">
              <mat-label>{{ t.fechaDeCaducidad }}</mat-label>
              <input
                matInput
                formControlName="caducidade"
                type="date"
                [attr.aria-label]="t.fechaDeCaducidad"
              />
            </mat-form-field>
          }
        </fieldset>

        <mat-form-field appearance="outline" class="data">
          <mat-label>{{ t.fechaDeEntrada }}</mat-label>
          <input
            matInput
            formControlName="dataEntrada"
            type="date"
            [attr.aria-label]="t.fechaDeEntrada"
          />
        </mat-form-field>

        <div class="barra-de-acao">
          @if (erroAoRegistrar(); as mensagem) {
            <p class="erro" role="alert">{{ mensagem }}</p>
          }
          @if (registrado(); as mensagem) {
            <p class="aviso-ok" role="status">✓ {{ mensagem }}</p>
          }
          <button
            mat-flat-button
            class="botao-grande largo"
            type="submit"
            [disabled]="registrando()"
          >
            {{ registrando() ? t.registrando : t.registrar }}
          </button>
        </div>
      </form>

      <section class="acabou">
        <h2>{{ t.seAcaboUnLote }}</h2>
        <p class="suave">{{ t.acabouExplicacao }}</p>
        <div class="caixa">
          <app-campo-de-busca
            [formControl]="ingredienteDoEsgotar"
            [rotulo]="t.ingrediente"
            [rotuloAcessivel]="t.ingredienteQueAcabou"
            [opcoes]="opcoesDeIngrediente()"
            [glossario]="true"
          />

          @if (ingredienteDoEsgotar.value !== null) {
            @if (lotes().length === 0) {
              <p class="suave">{{ t.semLotes }}</p>
            }
            <div class="lotes">
              @for (lote of lotes(); track lote.id) {
                <div
                  class="lote"
                  [class.confirmando]="confirmando() === lote.id"
                  [attr.data-testid]="'lote-' + lote.id"
                >
                  <div class="dados">
                    <strong class="numero">{{ lote.codigo }}</strong>
                    <span class="suave"
                      >{{ comum.caducidadeCurta(lote.validadeTexto) }} · {{ lote.produto }}</span
                    >
                  </div>
                  @if (confirmando() === lote.id) {
                    <p class="pergunta">{{ t.seguro }}</p>
                    <div class="acoes">
                      <button
                        mat-flat-button
                        class="botao-grande"
                        type="button"
                        (click)="esgotar(lote.id)"
                      >
                        {{ t.siSeAcabo }}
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
                  } @else {
                    <button
                      mat-stroked-button
                      class="botao-grande"
                      type="button"
                      (click)="confirmando.set(lote.id)"
                    >
                      {{ t.seAcabo }}
                    </button>
                  }
                </div>
              }
            </div>
            @if (erroAoEsgotar(); as mensagem) {
              <p class="erro" role="alert">{{ mensagem }}</p>
            }
          }
        </div>
      </section>
    }
  `,
  styles: `
    :host {
      display: block;
      max-width: 760px;
    }
    .centro {
      display: grid;
      place-items: center;
      padding: 32px;
    }
    h1 {
      font-size: 1.75rem;
      margin: 0;
    }
    h2 {
      font-size: 1.375rem;
      margin: 0;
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
      gap: 6px;
    }
    .aviso {
      margin: 0 0 8px;
      padding: 10px 14px;
      border-radius: 12px;
      background: var(--dp-fresa-fundo);
      color: var(--dp-fresa);
      font-weight: 700;
    }
    .data {
      width: min(100%, 320px);
    }

    /* Caducidad: o tipo em dois botões, os meses em grade, o ano com − / +. */
    .validade {
      margin: 4px 0 12px;
      padding: 0;
      border: 0;
      display: grid;
      gap: 12px;
    }
    legend {
      padding: 0;
      margin-bottom: 8px;
      font-weight: 700;
      font-size: 1.15rem;
    }
    .tipo {
      display: grid;
      grid-template-columns: 1fr 1fr;
      border: 2px solid var(--dp-verde);
      border-radius: 12px;
      overflow: hidden;
    }
    .tipo button,
    .mes {
      min-height: 56px;
      border: 0;
      background: var(--dp-branco);
      color: var(--dp-verde);
      font: inherit;
      font-weight: 700;
      cursor: pointer;
    }
    .tipo button[aria-pressed='true'],
    .mes[aria-pressed='true'] {
      background: var(--dp-verde);
      color: var(--dp-branco);
    }
    .meses {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 8px;
    }
    .mes {
      border: 1.5px solid var(--dp-borda);
      border-radius: 12px;
      text-transform: capitalize;
    }
    @media (min-width: 600px) {
      .meses {
        grid-template-columns: repeat(6, 1fr);
      }
    }
    .ano {
      display: flex;
      align-items: center;
      gap: 20px;
    }
    .ano strong {
      font-size: 2rem;
      min-width: 4ch;
      text-align: center;
    }
    .passo.mat-mdc-button-base {
      min-width: 64px;
      min-height: 56px;
      font-size: 1.75rem;
    }
    .largo {
      display: flex;
      width: 100%;
    }
    .erro {
      margin: 0;
    }

    /* "Se acabó": cada lote é um cartão, e a confirmação acontece dentro dele. */
    .acabou {
      margin-top: 32px;
    }
    .lotes {
      display: grid;
      gap: 10px;
      margin-top: 8px;
    }
    .lote {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 10px 16px;
      padding: 12px 14px;
      border: 1.5px solid var(--dp-borda);
      border-radius: 12px;
    }
    .lote.confirmando {
      border: 2px solid var(--dp-fresa);
      background: var(--dp-fresa-fundo);
    }
    .dados {
      display: flex;
      flex-direction: column;
    }
    .dados .suave {
      margin: 0;
    }
    .pergunta {
      flex-basis: 100%;
      margin: 0;
      color: var(--dp-fresa);
      font-weight: 700;
    }
    .acoes {
      display: flex;
      flex-wrap: wrap;
      gap: 10px;
    }
  `,
})
export class Entrada implements OnInit {
  private readonly cadastros = inject(CadastrosService);
  private readonly producao = inject(ProducaoService);

  protected readonly textos = textos;

  protected readonly carregando = signal(true);
  protected readonly erro = signal<string | null>(null);
  protected readonly fornecedores = signal<Fornecedor[]>([]);
  protected readonly ingredientes = signal<Ingrediente[]>([]);
  private readonly produtos = signal<Produto[]>([]);

  protected readonly formulario = new FormGroup({
    fornecedorId: new FormControl<number | null>(null),
    produtoId: new FormControl<number | null>(null),
    codigo: new FormControl('', { nonNullable: true }),
    soMesEAno: new FormControl(false, { nonNullable: true }),
    mes: new FormControl(1, { nonNullable: true }),
    ano: new FormControl('', { nonNullable: true }),
    caducidade: new FormControl('', { nonNullable: true }),
    dataEntrada: new FormControl('', { nonNullable: true }),
  });

  protected readonly fornecedorEscolhido = toSignal(
    this.formulario.controls.fornecedorId.valueChanges,
    { initialValue: null },
  );
  protected readonly soMesEAno = toSignal(this.formulario.controls.soMesEAno.valueChanges, {
    initialValue: false,
  });
  protected readonly mesEscolhido = toSignal(this.formulario.controls.mes.valueChanges, {
    initialValue: 1,
  });
  /** O ano de hoje, para o − / + da caducidad começar perto do certo. */
  private anoAtual = '';
  protected readonly produtosDoFornecedor = computed(() =>
    this.produtos().filter((p) => p.fornecedorId === this.fornecedorEscolhido()),
  );

  protected readonly registrando = signal(false);
  protected readonly erroAoRegistrar = signal<string | null>(null);
  protected readonly registrado = signal<string | null>(null);

  protected readonly ingredienteDoEsgotar = new FormControl<number | null>(null);

  protected readonly opcoesDeFornecedor = computed<OpcaoDeBusca[]>(() =>
    this.fornecedores().map((f) => ({ id: f.id, nome: f.nome })),
  );
  protected readonly opcoesDeProduto = computed<OpcaoDeBusca[]>(() =>
    this.produtosDoFornecedor().map((p) => ({
      id: p.id,
      nome: p.descricao,
      detalhe: this.nomeDoIngrediente(p.ingredienteId),
    })),
  );
  protected readonly opcoesDeIngrediente = computed<OpcaoDeBusca[]>(() =>
    this.ingredientes().map((i) => ({ id: i.id, nome: i.nome })),
  );
  protected readonly lotes = signal<LoteDisponivel[]>([]);
  protected readonly confirmando = signal<number | null>(null);
  protected readonly erroAoEsgotar = signal<string | null>(null);

  ngOnInit(): void {
    forkJoin({
      fornecedores: this.cadastros.fornecedores(),
      produtos: this.cadastros.produtos(),
      ingredientes: this.cadastros.ingredientes(),
      hoje: this.producao.hoje(),
    }).subscribe({
      next: ({ fornecedores, produtos, ingredientes, hoje }) => {
        this.fornecedores.set(fornecedores);
        this.produtos.set(produtos);
        this.ingredientes.set(ingredientes);
        this.formulario.controls.dataEntrada.setValue(hoje.data);
        this.anoAtual = hoje.data.slice(0, 4);
        this.formulario.controls.ano.setValue(this.anoAtual);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.erro.set(mensagemDeErro(erro));
        this.carregando.set(false);
      },
    });

    // Outro fornecedor: o produto escolhido deixa de valer.
    this.formulario.controls.fornecedorId.valueChanges.subscribe(() =>
      this.formulario.controls.produtoId.setValue(null),
    );
    this.ingredienteDoEsgotar.valueChanges.subscribe(() => this.carregarLotes());
  }

  protected nomeDoIngrediente(id: number): string {
    return this.ingredientes().find((i) => i.id === id)?.nome ?? '';
  }

  protected registrar(): void {
    this.registrado.set(null);
    const valores = this.formulario.getRawValue();
    const validade = this.validade();
    const t = textos().entradaMercancia;
    const problema =
      valores.produtoId === null
        ? t.faltaProduto
        : valores.codigo.trim() === ''
          ? t.faltaLote
          : validade === null
            ? t.faltaCaducidad
            : valores.dataEntrada === ''
              ? t.faltaEntrada
              : null;
    if (problema || valores.produtoId === null || validade === null) {
      this.erroAoRegistrar.set(problema);
      return;
    }

    this.registrando.set(true);
    this.erroAoRegistrar.set(null);
    this.cadastros
      .criarLote({
        produtoId: valores.produtoId,
        codigo: valores.codigo.trim(),
        validade,
        dataEntrada: valores.dataEntrada,
      })
      .subscribe({
        next: (lote) => {
          this.registrado.set(
            textos().entradaMercancia.registrado(lote.codigo, lote.validadeTexto),
          );
          this.registrando.set(false);
          // O próximo item costuma ser da mesma nota: ficam o fornecedor e a data de entrada.
          this.formulario.patchValue({
            produtoId: null,
            codigo: '',
            caducidade: '',
            ano: this.anoAtual,
            mes: 1,
            soMesEAno: false,
          });
          this.carregarLotes();
        },
        error: (erro: unknown) => {
          this.erroAoRegistrar.set(mensagemDeErro(erro));
          this.registrando.set(false);
        },
      });
  }

  protected usarSoMesEAno(soMesEAno: boolean): void {
    this.formulario.controls.soMesEAno.setValue(soMesEAno);
  }

  protected mudarAno(diferenca: number): void {
    const atual = Number(this.formulario.controls.ano.value) || Number(this.anoAtual);
    this.formulario.controls.ano.setValue(
      String(Math.min(2100, Math.max(2000, atual + diferenca))),
    );
  }

  protected esgotar(loteId: number): void {
    this.erroAoEsgotar.set(null);
    this.cadastros.esgotar(loteId).subscribe({
      next: () => {
        this.confirmando.set(null);
        this.carregarLotes();
      },
      error: (erro: unknown) => this.erroAoEsgotar.set(mensagemDeErro(erro)),
    });
  }

  /** A caducidad como a API recebe; nulo se faltar algo. A API confere se a data existe. */
  private validade(): Validade | null {
    const v = this.formulario.getRawValue();
    if (v.soMesEAno) {
      const ano = Number(v.ano.trim());
      return /^\d{4}$/.test(v.ano.trim()) ? { ano, mes: v.mes, dia: null } : null;
    }

    const partes = /^(\d{4})-(\d{2})-(\d{2})$/.exec(v.caducidade);
    return partes
      ? { ano: Number(partes[1]), mes: Number(partes[2]), dia: Number(partes[3]) }
      : null;
  }

  private carregarLotes(): void {
    const ingrediente = this.ingredienteDoEsgotar.value;
    if (ingrediente === null) {
      return;
    }

    this.cadastros.lotesDisponiveis(ingrediente).subscribe({
      next: (lotes) => this.lotes.set(lotes),
      error: (erro: unknown) => this.erroAoEsgotar.set(mensagemDeErro(erro)),
    });
  }
}
