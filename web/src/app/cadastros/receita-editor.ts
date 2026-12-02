import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable, forkJoin, of } from 'rxjs';
import { mensagemDeErro } from '../api/erros';
import { Categoria, Etapa, Ingrediente, ItemReceitaRequest, ReceitaDetalhe } from '../api/modelos';
import { CampoDeBusca } from '../busca/campo-de-busca';
import { OpcaoDeBusca } from '../busca/filtrar';
import { textos } from '../idioma/idioma';
import { ORDEM_DAS_CATEGORIAS, lerNumero } from '../producao/textos';
import { CadastrosService } from './cadastros.service';
import { ReceitasService } from './receitas.service';

type LinhaDoItem = FormGroup<{
  ingredienteId: FormControl<number | null>;
  quantidade: FormControl<string>;
  etapa: FormControl<Etapa>;
}>;

/**
 * Criar uma receita ou a versão seguinte. A versão nova já vem com a versão em uso, para
 * mudar só o que mudou (200 g de açúcar virando 250); a antiga fica guardada.
 */
@Component({
  selector: 'app-receita-editor',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
    RouterLink,
    CampoDeBusca,
  ],
  template: `
    @let t = textos().recetas;
    @let comum = textos().comum;
    @if (carregando()) {
      <div class="centro"><mat-spinner diameter="48" [attr.aria-label]="comum.cargando" /></div>
    } @else if (erro(); as mensagem) {
      <p class="erro" role="alert">{{ mensagem }}</p>
      <a mat-stroked-button class="botao-grande" routerLink="/gestion/recetas">{{
        t.volverALasRecetas
      }}</a>
    } @else {
      <h1>{{ receita() ? t.nuevaVersionDe(receita()!.nome) : t.nueva }}</h1>

      <form [formGroup]="formulario" (ngSubmit)="salvar()">
        <section class="caixa campos">
          <h2>{{ t.sabor }}</h2>
          @if (!receita()) {
            <mat-form-field appearance="outline">
              <mat-label>{{ t.nombreDelSabor }}</mat-label>
              <input
                matInput
                formControlName="nome"
                autocomplete="off"
                [attr.aria-label]="t.nombreDelSabor"
              />
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>{{ t.categoria }}</mat-label>
              <select matNativeControl formControlName="categoria" [attr.aria-label]="t.categoria">
                @for (c of ordemDasCategorias; track c) {
                  <option [ngValue]="c">{{ comum.categorias[c] }}</option>
                }
              </select>
            </mat-form-field>
          }
          <mat-form-field appearance="outline" class="curto">
            <mat-label>{{ t.paletasPorReceta }}</mat-label>
            <input
              matInput
              class="numero"
              formControlName="rendimento"
              inputmode="numeric"
              autocomplete="off"
              [attr.aria-label]="t.paletasPorReceta"
            />
          </mat-form-field>
          <mat-checkbox formControlName="pasteuriza">{{ t.sePasteuriza }}</mat-checkbox>
        </section>

        <h2 class="titulo-itens">{{ t.ingredientesDeUnaReceta }}</h2>
        <div formArrayName="itens" class="itens">
          @for (linha of itens.controls; track linha; let i = $index) {
            <div class="item" [formGroupName]="i" [attr.data-testid]="'item-' + i">
              <div class="topo-item">
                <strong>{{ t.linhaN(i + 1) }}</strong>
                <button
                  mat-button
                  type="button"
                  class="tirar"
                  (click)="tirar(i)"
                  [attr.aria-label]="t.quitarN(i + 1)"
                >
                  {{ t.quitar }}
                </button>
              </div>
              <div class="campos-item">
                <app-campo-de-busca
                  class="ingrediente"
                  formControlName="ingredienteId"
                  [rotulo]="t.ingrediente"
                  [rotuloAcessivel]="t.ingredienteN(i + 1)"
                  [opcoes]="opcoesDeIngrediente()"
                  [glossario]="true"
                />
                <mat-form-field appearance="outline" class="quantidade">
                  <mat-label>{{ t.cantidad }}</mat-label>
                  <input
                    matInput
                    class="numero"
                    formControlName="quantidade"
                    inputmode="decimal"
                    autocomplete="off"
                    [attr.aria-label]="t.cantidadN(i + 1)"
                  />
                  <span matTextSuffix>{{ unidadeDa(linha.controls.ingredienteId.value) }}</span>
                </mat-form-field>
                <mat-form-field appearance="outline" class="etapa">
                  <mat-label>{{ t.etapa }}</mat-label>
                  <select
                    matNativeControl
                    formControlName="etapa"
                    [attr.aria-label]="t.etapaN(i + 1)"
                  >
                    @for (e of ordemDasEtapas; track e) {
                      <option [ngValue]="e">{{ comum.etapas[e] }}</option>
                    }
                  </select>
                </mat-form-field>
              </div>
            </div>
          }
        </div>
        <button
          mat-stroked-button
          class="botao-grande acrescentar"
          type="button"
          (click)="acrescentar()"
        >
          {{ t.anadirIngrediente }}
        </button>

        @if (receita()) {
          <mat-form-field appearance="outline" class="largo motivo">
            <mat-label>{{ t.motivoDoCambio }}</mat-label>
            <input
              matInput
              formControlName="motivo"
              autocomplete="off"
              [attr.aria-label]="t.motivoDoCambioCurto"
            />
          </mat-form-field>
        }

        <div class="barra-de-acao">
          @if (erroAoSalvar(); as mensagem) {
            <p class="erro" role="alert">{{ mensagem }}</p>
          }
          <div class="acoes">
            <button
              mat-flat-button
              class="botao-grande principal"
              type="submit"
              [disabled]="salvando()"
            >
              {{ receita() ? t.guardarVersion : t.crear }}
            </button>
            <a
              mat-stroked-button
              class="botao-grande"
              [routerLink]="receita() ? ['/gestion/recetas', receita()!.id] : ['/gestion/recetas']"
              >{{ comum.cancelar }}</a
            >
          </div>
        </div>
      </form>
    }
  `,
  styles: `
    :host {
      display: block;
      max-width: 860px;
    }
    .centro {
      display: grid;
      place-items: center;
      padding: 32px;
    }
    h1 {
      font-size: 1.75rem;
      margin: 0 0 16px;
    }
    h2 {
      font-size: 1.25rem;
      margin: 0 0 12px;
    }
    .caixa {
      padding: 16px 20px;
      border: 1.5px solid var(--dp-borda);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
    }
    .campos {
      display: grid;
      gap: 4px;
    }
    .curto {
      width: min(100%, 260px);
    }
    .titulo-itens {
      margin-top: 24px;
    }

    /* Cada ingrediente é um cartão: o número da linha, o "Quitar" à vista, e os três campos. */
    .itens {
      display: grid;
      gap: 10px;
    }
    .item {
      padding: 12px 16px 4px;
      border: 1.5px solid var(--dp-borda);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
    }
    .topo-item {
      display: flex;
      align-items: center;
      justify-content: space-between;
      margin-bottom: 6px;
    }
    .tirar {
      color: var(--dp-fresa);
      min-height: 44px;
    }
    .campos-item {
      display: flex;
      flex-wrap: wrap;
      gap: 0 12px;
    }
    .ingrediente {
      flex: 2 1 240px;
    }
    .quantidade {
      flex: 1 1 140px;
    }
    .etapa {
      flex: 1 1 140px;
    }
    .acrescentar {
      display: flex;
      width: 100%;
      margin-top: 10px;
      border-style: dashed;
    }
    .largo {
      width: 100%;
    }
    .motivo {
      margin-top: 16px;
    }
    .erro {
      margin: 0;
    }
    .acoes {
      display: flex;
      flex-wrap: wrap;
      gap: 10px;
    }
    .principal {
      flex: 1 1 220px;
    }
  `,
})
export class EditorDeReceita implements OnInit {
  private readonly receitas = inject(ReceitasService);
  private readonly cadastros = inject(CadastrosService);
  private readonly rota = inject(ActivatedRoute);
  private readonly router = inject(Router);

  protected readonly textos = textos;
  protected readonly ordemDasCategorias = ORDEM_DAS_CATEGORIAS;
  protected readonly ordemDasEtapas: Etapa[] = ['Massa', 'Recheio', 'Decoracao'];

  protected readonly carregando = signal(true);
  protected readonly erro = signal<string | null>(null);
  protected readonly ingredientes = signal<Ingrediente[]>([]);
  protected readonly opcoesDeIngrediente = computed<OpcaoDeBusca[]>(() =>
    this.ingredientes().map((i) => ({ id: i.id, nome: i.nome })),
  );
  /** A receita da versão nova; nulo ao criar uma receita. */
  protected readonly receita = signal<ReceitaDetalhe | null>(null);
  protected readonly salvando = signal(false);
  protected readonly erroAoSalvar = signal<string | null>(null);

  protected readonly itens = new FormArray<LinhaDoItem>([]);
  protected readonly formulario = new FormGroup({
    nome: new FormControl('', { nonNullable: true }),
    categoria: new FormControl<Categoria>('Frutas', { nonNullable: true }),
    rendimento: new FormControl('', { nonNullable: true }),
    pasteuriza: new FormControl(false, { nonNullable: true }),
    motivo: new FormControl('', { nonNullable: true }),
    itens: this.itens,
  });

  ngOnInit(): void {
    const id = this.rota.snapshot.paramMap.get('id');
    const receita$: Observable<ReceitaDetalhe | null> = id
      ? this.receitas.receita(Number(id))
      : of(null);

    forkJoin({ ingredientes: this.cadastros.ingredientes(), receita: receita$ }).subscribe({
      next: ({ ingredientes, receita }) => {
        this.ingredientes.set(ingredientes.filter((i) => i.tipo === 'Receita'));
        this.receita.set(receita);
        const emUso = receita?.versoes.find((v) => v.ativa);
        if (emUso) {
          this.formulario.patchValue({
            rendimento: String(emUso.rendimentoPorReceita),
            pasteuriza: emUso.pasteuriza,
          });
          emUso.itens.forEach((i) =>
            this.itens.push(
              this.linha(i.ingredienteId, String(i.quantidade).replace('.', ','), i.etapa),
            ),
          );
        } else {
          this.acrescentar();
        }

        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.erro.set(mensagemDeErro(erro));
        this.carregando.set(false);
      },
    });
  }

  protected acrescentar(): void {
    this.itens.push(this.linha(null, '', 'Massa'));
  }

  protected tirar(indice: number): void {
    this.itens.removeAt(indice);
  }

  protected unidadeDa(ingredienteId: number | null): string {
    const ingrediente = this.ingredientes().find((i) => i.id === ingredienteId);
    return ingrediente ? textos().comum.simbolos[ingrediente.unidade] : '';
  }

  protected salvar(): void {
    const valores = this.formulario.getRawValue();
    const rendimento = Number(valores.rendimento.trim());
    const itens: ItemReceitaRequest[] = valores.itens.map((l) => ({
      ingredienteId: l.ingredienteId ?? 0,
      quantidade: lerNumero(l.quantidade),
      etapa: l.etapa,
    }));

    const problema = this.problema(
      valores.nome,
      rendimento,
      valores.itens.map((l) => l.ingredienteId),
      itens,
    );
    if (problema) {
      this.erroAoSalvar.set(problema);
      return;
    }

    this.salvando.set(true);
    this.erroAoSalvar.set(null);
    const receita = this.receita();
    const chamada = receita
      ? this.receitas.novaVersao(receita.id, {
          rendimentoPorReceita: rendimento,
          pasteuriza: valores.pasteuriza,
          itens,
          motivo: valores.motivo.trim() || null,
        })
      : this.receitas.criar({
          nome: valores.nome.trim(),
          categoria: valores.categoria,
          rendimentoPorReceita: rendimento,
          pasteuriza: valores.pasteuriza,
          itens,
        });

    chamada.subscribe({
      next: (salva) => void this.router.navigate(['/gestion/recetas', salva.id]),
      error: (erro: unknown) => {
        this.erroAoSalvar.set(mensagemDeErro(erro));
        this.salvando.set(false);
      },
    });
  }

  /** O que dá para conferir sem a API; o resto ela confere, e responde em espanhol. */
  private problema(
    nome: string,
    rendimento: number,
    escolhidos: (number | null)[],
    itens: ItemReceitaRequest[],
  ): string | null {
    if (!this.receita() && nome.trim() === '') {
      return textos().recetas.faltaNome;
    }

    if (!Number.isInteger(rendimento) || rendimento <= 0) {
      return textos().recetas.rendimentoInvalido;
    }

    if (itens.length === 0) {
      return textos().recetas.semIngredientes;
    }

    if (escolhidos.some((id) => id === null)) {
      return textos().recetas.linhaSemIngrediente;
    }

    if (itens.some((i) => !Number.isFinite(i.quantidade) || i.quantidade <= 0)) {
      return textos().recetas.quantidadeInvalida;
    }

    const chaves = itens.map((i) => `${i.ingredienteId}-${i.etapa}`);
    if (new Set(chaves).size !== chaves.length) {
      return textos().recetas.repetido;
    }

    return null;
  }

  private linha(ingredienteId: number | null, quantidade: string, etapa: Etapa): LinhaDoItem {
    return new FormGroup({
      ingredienteId: new FormControl<number | null>(ingredienteId),
      quantidade: new FormControl(quantidade, { nonNullable: true }),
      etapa: new FormControl<Etapa>(etapa, { nonNullable: true }),
    });
  }
}
