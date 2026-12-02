import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { HttpErrorResponse } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { mensagemDeErro } from '../api/erros';
import { DiaProducao, SaborProduzido } from '../api/modelos';
import { locale, textos } from '../idioma/idioma';
import { EstadoDeVolta } from './estado-de-volta';
import { ProducaoService, relatorios } from './producao.service';

/** O tablet pode ter teclado com vírgula ou com ponto: "-19,5" e "-19.5" valem igual. */
export function lerTemperatura(texto: string): number {
  return Number(texto.trim().replace(',', '.'));
}

function temperaturaValida(controle: AbstractControl<string>): ValidationErrors | null {
  const valor = controle.value?.trim() ?? '';
  if (valor === '') {
    return null; // o "required" cuida do vazio.
  }

  const numero = lerTemperatura(valor);
  return Number.isFinite(numero) && numero >= -60 && numero <= 30 ? null : { temperatura: true };
}

export interface ProximoPasso {
  texto: string;
  botao: string;
}

/** O que falta num sabor em andamento, na ordem da leva: a pasteurização (ou o pH) e depois contar as paletas. */
export function proximoPasso(sabor: SaborProduzido): ProximoPasso {
  if (sabor.pasteuriza && sabor.pasteurizacao === 'Pendente') {
    return textos().hoy.passos.pasteurizar;
  }
  if (!sabor.pasteuriza && sabor.statusPh === 'Pendente') {
    return textos().hoy.passos.ph;
  }

  return textos().hoy.passos.terminar;
}

/**
 * A tela inicial. Sem dia aberto, pede as temperaturas e abre a produção. Com o dia aberto, o lote em destaque e,
 * em cada sabor, o próximo passo escrito por extenso, com o botão que leva até ele.
 */
@Component({
  selector: 'app-hoje',
  imports: [
    DatePipe,
    DecimalPipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
    RouterLink,
  ],
  template: `
    @let tx = textos().hoy;
    @let comum = textos().comum;
    @if (carregando()) {
      <div class="centro"><mat-spinner diameter="48" [attr.aria-label]="comum.cargando" /></div>
    } @else if (erroAoCarregar(); as mensagem) {
      <div class="caixa">
        <p class="erro" role="alert">{{ mensagem }}</p>
        <button mat-flat-button class="botao-grande" type="button" (click)="carregar()">
          {{ comum.reintentar }}
        </button>
      </div>
    } @else {
      <header class="cabecalho">
        <p class="data">{{ data() | date: 'fullDate' : undefined : locale() }}</p>
        <h1>{{ tx.titulo }}</h1>
      </header>
      @if (avisoDeVolta(); as mensagem) {
        <p class="aviso-ok volta" role="status">✓ {{ mensagem }}</p>
      }

      @if (dia(); as dia) {
        <div class="painel">
          <div class="topo-dia">
            <div class="lote">
              <div>
                <span class="rotulo">{{ tx.lote }}</span>
                <strong class="numero codigo" data-testid="lote">{{ dia.codigoLote }}</strong>
              </div>
              <div class="validade">
                <span class="rotulo">{{ tx.caduca }}</span>
                <strong class="numero">{{ dia.validadeProduto }}</strong>
              </div>
            </div>

            @for (alerta of dia.alertas; track alerta) {
              <p class="aviso" role="status">{{ alerta }}</p>
            }
          </div>

          <section class="sabores" aria-labelledby="titulo-sabores">
            <h2 id="titulo-sabores" class="titulo-sabores">{{ tx.saboresDeHoy }}</h2>

            @if (dia.sabores.length === 0 && dia.status === 'Aberto') {
              <p class="suave">{{ tx.nenhumSabor }}</p>
            }

            @for (sabor of emOrdem(dia); track sabor.numero) {
              <article
                class="sabor"
                [class.terminado]="sabor.status === 'Finalizado'"
                [attr.data-testid]="'sabor-' + sabor.numero"
              >
                <div class="linha">
                  <h3>{{ sabor.nomeReceita }}</h3>
                  @if (sabor.status === 'Finalizado') {
                    <span class="estado ok">{{ tx.terminado }}</span>
                  } @else {
                    <span class="estado">{{ tx.emCurso }}</span>
                  }
                </div>
                <p class="suave">
                  {{ comum.receitas(sabor.quantidadeDeReceitas) }} ·
                  {{ comum.previstoPaletas(sabor.rendimentoPrevisto) }}
                </p>
                @if (sabor.status === 'Finalizado') {
                  <p class="resultado">
                    {{ tx.salieron }} <strong>{{ tx.paletas(sabor.quantidadeProduzida) }}</strong>
                  </p>
                } @else {
                  @let passo = proximo(sabor);
                  <p class="passo">
                    {{ tx.siguientePaso }} <strong>{{ passo.texto }}</strong>
                  </p>
                  <a
                    mat-flat-button
                    class="botao-grande largo"
                    [routerLink]="['/sabores', sabor.numero]"
                    >{{ passo.botao }}</a
                  >
                }
              </article>
            }

            @if (dia.status === 'Aberto') {
              <div class="acoes">
                @if (dia.sabores.length === 0) {
                  <a mat-flat-button class="botao-grande largo" routerLink="/sabores/nuevo">{{
                    tx.empezarUnSabor
                  }}</a>
                } @else {
                  <a mat-stroked-button class="botao-grande largo" routerLink="/sabores/nuevo">{{
                    tx.empezarOtroSabor
                  }}</a>
                }

                @if (emAndamento(dia).length > 0) {
                  <p class="suave fechar-bloqueado" data-testid="falta-terminar">
                    {{ tx.paraCerrar(emAndamento(dia).join(', ')) }}
                  </p>
                } @else if (dia.sabores.length > 0) {
                  <a mat-stroked-button class="botao-grande largo" routerLink="/cerrar">{{
                    tx.cerrarElDia
                  }}</a>
                }
              </div>
            } @else {
              <div class="caixa fechado" data-testid="dia-cerrado">
                <h2>{{ tx.diaCerrado }}</h2>
                <p>{{ tx.limpiezaHecha(dia.itensLimpos.join(', ')) }}</p>
                <div class="downloads">
                  <a
                    mat-flat-button
                    class="botao-grande"
                    [href]="relatorios.pdf(dia.data)"
                    download
                    >{{ tx.descargarPdf }}</a
                  >
                  <a
                    mat-stroked-button
                    class="botao-grande"
                    [href]="relatorios.excel(dia.data)"
                    download
                    >{{ tx.descargarExcel }}</a
                  >
                </div>
              </div>
            }
          </section>

          <!-- Depois dos sabores: no celular, primeiro o que falta fazer. No computador, vai para a coluna do lote. -->
          <section class="registro caixa" [attr.aria-label]="tx.registroDoDia">
            <h2>{{ tx.temperaturas }}</h2>
            <ul class="lista">
              @for (t of dia.temperaturas; track t.equipamento) {
                <li>
                  <span>{{ t.equipamento }}</span>
                  <strong class="numero">{{ t.celsius | number: '1.0-1' : locale() }} °C</strong>
                </li>
              }
            </ul>

            <h2>{{ tx.paloYEnvoltorio }}</h2>
            @if (dia.materiais.length === 0) {
              <p class="suave">{{ tx.semMateriais }}</p>
            }
            <ul class="lista">
              @for (m of dia.materiais; track m.ingredienteId) {
                <li>
                  <span>{{ m.ingrediente }}</span>
                  <strong class="numero">{{ m.codigo }}</strong>
                </li>
              }
            </ul>
          </section>
        </div>
      } @else {
        <section class="caixa abrir" aria-labelledby="titulo-abrir">
          <h2 id="titulo-abrir">{{ tx.abrirProduccion }}</h2>
          <p class="suave">{{ tx.anoteTemperaturas }}</p>
          <form [formGroup]="formulario" (ngSubmit)="abrir()" class="formulario">
            @for (equipamento of equipamentos(); track equipamento) {
              <mat-form-field appearance="outline">
                <mat-label>{{ equipamento }} (°C)</mat-label>
                <input
                  matInput
                  [formControlName]="equipamento"
                  inputmode="decimal"
                  autocomplete="off"
                  [attr.aria-label]="tx.temperaturaDe(equipamento)"
                />
                <mat-error>{{ tx.temperaturaInvalida }}</mat-error>
              </mat-form-field>
            }
            @if (erroAoAbrir(); as mensagem) {
              <p class="erro" role="alert">{{ mensagem }}</p>
            }
            <button mat-flat-button class="botao-grande largo" type="submit" [disabled]="abrindo()">
              {{ abrindo() ? tx.abriendo : tx.abrir }}
            </button>
          </form>
        </section>
      }
    }
  `,
  styles: `
    :host {
      display: block;
    }
    .centro {
      display: grid;
      place-items: center;
      padding: 48px;
    }
    .cabecalho {
      margin-bottom: 16px;
    }
    .volta {
      margin-bottom: 16px;
    }
    h1 {
      font-size: 1.75rem;
      margin: 0;
    }
    .data {
      margin: 0 0 2px;
      color: var(--dp-texto-suave);
    }
    /* Só a primeira letra: "Martes, 1 de diciembre", e não "Martes, 1 De Diciembre" (capitalize). */
    .data::first-letter {
      text-transform: uppercase;
    }
    h2 {
      font-size: 1.125rem;
      margin: 0 0 8px;
    }
    h2 + p,
    .lista + h2 {
      margin-top: 16px;
    }
    .suave {
      color: var(--dp-texto-suave);
      margin: 0;
    }

    .painel {
      display: grid;
      gap: 16px;
    }
    .topo-dia,
    .sabores {
      display: grid;
      gap: 12px;
      align-content: start;
    }

    /* O lote, na cor do palito: é o que vai escrito na embalagem e no registro. */
    .lote {
      display: flex;
      justify-content: space-between;
      align-items: flex-end;
      gap: 16px;
      padding: 16px 20px;
      border-radius: var(--dp-raio);
      background: var(--dp-madeira);
      color: var(--dp-madeira-tinta);
    }
    .lote > div {
      display: flex;
      flex-direction: column;
    }
    .rotulo {
      font-size: 1rem;
    }
    .codigo {
      font-size: 3rem;
      line-height: 1;
      letter-spacing: 0.02em;
      color: var(--dp-verde);
    }
    .validade {
      text-align: right;
      font-size: 1.375rem;
    }

    .caixa {
      padding: 16px 20px;
      border: 1.5px solid var(--dp-borda);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
    }
    .lista {
      list-style: none;
      margin: 0;
      padding: 0;
    }
    .lista li {
      display: flex;
      justify-content: space-between;
      gap: 12px;
      padding: 6px 0;
      border-bottom: 1px solid var(--dp-verde-claro);
    }
    .lista li:last-child {
      border-bottom: 0;
    }
    .aviso {
      margin: 0;
      padding: 12px 16px;
      border-radius: 12px;
      border: 2px solid var(--dp-fresa);
      background: var(--dp-fresa-fundo);
      color: var(--dp-fresa);
      font-weight: 700;
    }

    .titulo-sabores {
      font-size: 1.375rem;
      margin: 8px 0 0;
    }
    .sabor {
      display: grid;
      gap: 6px;
      padding: 16px 20px;
      border: 2px solid var(--dp-verde);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
    }
    .sabor.terminado {
      border: 1.5px solid var(--dp-borda);
    }
    .linha {
      display: flex;
      justify-content: space-between;
      align-items: baseline;
      gap: 12px;
    }
    h3 {
      font-size: 1.375rem;
      margin: 0;
    }
    .estado {
      flex: none;
      font-weight: 700;
      font-size: 1rem;
      color: var(--dp-texto-suave);
    }
    .estado.ok {
      color: var(--dp-kiwi);
    }
    .passo,
    .resultado {
      margin: 4px 0;
    }
    .largo {
      display: flex;
      width: 100%;
    }
    .acoes {
      display: grid;
      gap: 12px;
      margin-top: 4px;
    }
    .fechar-bloqueado {
      text-align: center;
    }
    .downloads {
      display: flex;
      flex-wrap: wrap;
      gap: 12px;
      margin-top: 12px;
    }

    .abrir {
      max-width: 560px;
    }
    .formulario {
      display: grid;
      gap: 4px;
      padding-top: 16px;
    }

    /* Tablet deitado e computador: o dia à esquerda, os sabores à direita. */
    @media (min-width: 1024px) {
      .painel {
        grid-template-columns: 340px minmax(0, 1fr);
        grid-template-areas:
          'topo sabores'
          'registro sabores';
        grid-template-rows: auto 1fr;
        gap: 24px;
        align-items: start;
      }
      .topo-dia {
        grid-area: topo;
      }
      .registro {
        grid-area: registro;
      }
      .sabores {
        grid-area: sabores;
      }
      .titulo-sabores {
        margin-top: 0;
      }
    }
  `,
})
export class Hoje implements OnInit {
  private readonly producao = inject(ProducaoService);

  protected readonly carregando = signal(true);
  protected readonly erroAoCarregar = signal<string | null>(null);
  protected readonly data = signal<string | null>(null);
  protected readonly dia = signal<DiaProducao | null>(null);
  protected readonly equipamentos = signal<string[]>([]);
  protected readonly abrindo = signal(false);
  protected readonly erroAoAbrir = signal<string | null>(null);
  /** O que a tela anterior mandou dizer ("Mango terminado: 92 paletas."), pelo state da navegação. */
  protected readonly avisoDeVolta = signal<string | null>(null);

  protected formulario = new FormGroup<Record<string, FormControl<string>>>({});

  protected readonly relatorios = relatorios;
  protected readonly textos = textos;
  protected readonly locale = locale;
  protected readonly proximo = proximoPasso;

  /** Os que ainda têm o que fazer vêm primeiro; dentro de cada grupo, na ordem em que começaram. */
  protected emOrdem(dia: DiaProducao): SaborProduzido[] {
    return [...dia.sabores].sort(
      (a, b) =>
        Number(a.status === 'Finalizado') - Number(b.status === 'Finalizado') ||
        a.numero - b.numero,
    );
  }

  protected emAndamento(dia: DiaProducao): string[] {
    return dia.sabores.filter((s) => s.status === 'EmAndamento').map((s) => s.nomeReceita);
  }

  ngOnInit(): void {
    this.lerAvisoDeVolta();
    this.carregar();
  }

  /** Mostra uma vez: tira o aviso do histórico, para não voltar se a página recarregar. */
  private lerAvisoDeVolta(): void {
    const estado = (history.state ?? {}) as EstadoDeVolta;
    if (estado.aviso) {
      this.avisoDeVolta.set(estado.aviso);
      history.replaceState({ ...history.state, aviso: undefined }, '');
    }
  }

  protected carregar(): void {
    this.carregando.set(true);
    this.erroAoCarregar.set(null);
    forkJoin({ configuracao: this.producao.configuracao(), hoje: this.producao.hoje() }).subscribe({
      next: ({ configuracao, hoje }) => {
        this.equipamentos.set(configuracao.equipamentos);
        this.formulario = new FormGroup<Record<string, FormControl<string>>>(
          Object.fromEntries(
            configuracao.equipamentos.map((e) => [
              e,
              new FormControl('', {
                nonNullable: true,
                validators: [Validators.required, temperaturaValida],
              }),
            ]),
          ),
        );
        this.data.set(hoje.data);
        this.dia.set(hoje.dia);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.erroAoCarregar.set(mensagemDeErro(erro));
        this.carregando.set(false);
      },
    });
  }

  protected abrir(): void {
    if (this.formulario.invalid) {
      this.formulario.markAllAsTouched();
      return;
    }

    const valores = this.formulario.getRawValue();
    const temperaturas = this.equipamentos().map((equipamento) => ({
      equipamento,
      celsius: lerTemperatura(valores[equipamento] ?? ''),
    }));

    this.abrindo.set(true);
    this.erroAoAbrir.set(null);
    this.producao.abrirDia({ temperaturas }).subscribe({
      next: (dia) => {
        this.dia.set(dia);
        this.abrindo.set(false);
      },
      error: (erro: unknown) => {
        this.abrindo.set(false);
        // Outro aparelho abriu o dia antes: basta mostrar o que já existe.
        if (erro instanceof HttpErrorResponse && erro.status === 409) {
          this.carregar();
          return;
        }

        this.erroAoAbrir.set(mensagemDeErro(erro));
      },
    });
  }
}
