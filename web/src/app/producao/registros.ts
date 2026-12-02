import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Observable, map } from 'rxjs';
import { mensagemDeErro } from '../api/erros';
import { DiaResumo } from '../api/modelos';
import { locale, textos } from '../idioma/idioma';
import { ProducaoService, relatorios } from './producao.service';

/**
 * Os registros de dias anteriores, para quando a inspeção pede um dia ("muéstrame el 247"):
 * busca por lote ou por fecha, e o Excel de um período inteiro.
 */
@Component({
  selector: 'app-registros',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  template: `
    @let t = textos().registros;
    @let comum = textos().comum;
    <header>
      <h1>{{ t.titulo }}</h1>
      <p class="suave">{{ t.explicacao }}</p>
    </header>

    <!-- Com [formGroup], o Angular intercepta o envio; sem ele, "Buscar" recarregaria a página. -->
    <form class="caixa busca" [formGroup]="busca" (ngSubmit)="buscar()">
      <mat-form-field appearance="outline" class="campo-lote">
        <mat-label>{{ t.lote }}</mat-label>
        <input
          matInput
          class="numero"
          [formControl]="lote"
          placeholder="L247"
          autocomplete="off"
          autocapitalize="characters"
          [attr.aria-label]="t.lote"
        />
      </mat-form-field>
      <span class="ou">{{ t.ou }}</span>
      <mat-form-field appearance="outline" class="campo-data">
        <mat-label>{{ t.fecha }}</mat-label>
        <input matInput [formControl]="data" type="date" [attr.aria-label]="t.fecha" />
      </mat-form-field>
      <div class="botoes">
        <button mat-flat-button class="botao-grande" type="submit">{{ t.buscar }}</button>
        <button mat-stroked-button class="botao-grande" type="button" (click)="todos()">
          {{ t.verTodos }}
        </button>
      </div>
    </form>

    @if (carregando()) {
      <div class="centro"><mat-spinner diameter="40" [attr.aria-label]="comum.cargando" /></div>
    } @else if (erro(); as mensagem) {
      <p class="erro" role="alert">{{ mensagem }}</p>
    } @else {
      @if (dias().length === 0) {
        <p class="suave vazio">{{ t.nenhumDia }}</p>
      }
      <div class="dias">
        @for (dia of dias(); track dia.id) {
          <article class="dia" [attr.data-testid]="'dia-' + dia.data">
            <div class="quando">
              <strong class="numero lote">{{ dia.codigoLote }}</strong>
              <div>
                <p class="data">{{ dia.data | date: 'fullDate' : undefined : locale() }}</p>
                <p class="suave detalhe">
                  {{ t.sabores(dia.sabores) }} ·
                  <span class="estado" [class.fechado]="dia.status === 'Fechado'">{{
                    dia.status === 'Fechado' ? t.cerrado : t.emCurso
                  }}</span>
                </p>
              </div>
            </div>
            <div class="downloads">
              <a mat-stroked-button class="botao-grande" [href]="relatorios.pdf(dia.data)" download
                >PDF</a
              >
              <a
                mat-stroked-button
                class="botao-grande"
                [href]="relatorios.excel(dia.data)"
                download
                >Excel</a
              >
            </div>
          </article>
        }
      </div>
    }

    <section class="periodo">
      <h2>{{ t.excelDoPeriodo }}</h2>
      <p class="suave">{{ t.periodoExplicacao }}</p>
      <div class="caixa busca">
        <mat-form-field appearance="outline" class="campo-data">
          <mat-label>{{ t.desde }}</mat-label>
          <input matInput [formControl]="desde" type="date" [attr.aria-label]="t.desde" />
        </mat-form-field>
        <mat-form-field appearance="outline" class="campo-data">
          <mat-label>{{ t.hasta }}</mat-label>
          <input matInput [formControl]="hasta" type="date" [attr.aria-label]="t.hasta" />
        </mat-form-field>
        @if (linkDoPeriodo(); as link) {
          <a mat-flat-button class="botao-grande" [href]="link" download data-testid="periodo">{{
            t.descargarExcel
          }}</a>
        } @else {
          <p class="suave invalido" data-testid="periodo-invalido">{{ t.periodoInvalido }}</p>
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
    .busca {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 4px 12px;
    }
    .campo-lote {
      width: min(100%, 200px);
    }
    .campo-data {
      width: min(100%, 220px);
    }
    .ou {
      color: var(--dp-texto-suave);
      padding-bottom: 20px;
    }
    .botoes {
      display: flex;
      flex-wrap: wrap;
      gap: 10px;
      padding-bottom: 20px;
    }
    .centro {
      display: grid;
      place-items: center;
      padding: 32px;
    }
    .vazio {
      margin-top: 16px;
    }

    /* Cada dia: o lote grande (é o que a inspeção pergunta), a data, e os dois arquivos à mão. */
    .dias {
      display: grid;
      gap: 10px;
      margin-top: 16px;
    }
    .dia {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 12px 20px;
      padding: 14px 18px;
      border: 1.5px solid var(--dp-borda);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
    }
    .quando {
      display: flex;
      align-items: center;
      gap: 16px;
    }
    .lote {
      padding: 6px 12px;
      border-radius: 10px;
      background: var(--dp-madeira);
      color: var(--dp-verde);
      font-size: 1.5rem;
    }
    .data {
      margin: 0;
      font-weight: 700;
    }
    .data::first-letter {
      text-transform: uppercase;
    }
    .detalhe {
      margin: 0;
    }
    .estado {
      font-weight: 700;
    }
    .estado.fechado {
      color: var(--dp-kiwi);
    }
    .downloads {
      display: flex;
      gap: 10px;
    }
    .periodo {
      margin-top: 32px;
    }
    .invalido {
      margin: 0 0 20px;
    }
  `,
})
export class Registros implements OnInit {
  private readonly producao = inject(ProducaoService);

  protected readonly relatorios = relatorios;
  protected readonly textos = textos;
  protected readonly locale = locale;
  protected readonly lote = new FormControl('', { nonNullable: true });
  protected readonly data = new FormControl('', { nonNullable: true });
  protected readonly busca = new FormGroup({ lote: this.lote, data: this.data });
  protected readonly desde = new FormControl('', { nonNullable: true });
  protected readonly hasta = new FormControl('', { nonNullable: true });

  protected readonly carregando = signal(true);
  protected readonly erro = signal<string | null>(null);
  protected readonly dias = signal<DiaResumo[]>([]);
  protected readonly linkDoPeriodo = signal<string | null>(null);

  ngOnInit(): void {
    this.todos();
    const atualizarPeriodo = (): void => {
      const desde = this.desde.value;
      const hasta = this.hasta.value;
      // As datas vêm como "2026-11-12": comparar o texto é comparar a data.
      this.linkDoPeriodo.set(
        desde && hasta && desde <= hasta ? relatorios.periodo(desde, hasta) : null,
      );
    };
    this.desde.valueChanges.subscribe(atualizarPeriodo);
    this.hasta.valueChanges.subscribe(atualizarPeriodo);
  }

  protected todos(): void {
    this.lote.setValue('');
    this.data.setValue('');
    this.carregar(this.producao.listarDias());
  }

  protected buscar(): void {
    const lote = this.lote.value.trim();
    const data = this.data.value;
    if (lote) {
      this.carregar(this.producao.listarDias(lote));
    } else if (data) {
      this.carregar(
        this.producao
          .dia(data)
          .pipe(
            map((d) => [
              {
                id: d.id,
                data: d.data,
                codigoLote: d.codigoLote,
                status: d.status,
                sabores: d.sabores.length,
              },
            ]),
          ),
        true,
      );
    } else {
      this.todos();
    }
  }

  /** `semDiaNaoEErro`: buscar uma data sem produção é normal, e não um erro. */
  private carregar(busca: Observable<DiaResumo[]>, semDiaNaoEErro = false): void {
    this.carregando.set(true);
    this.erro.set(null);
    busca.subscribe({
      next: (dias) => {
        this.dias.set(dias);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        if (semDiaNaoEErro && erro instanceof HttpErrorResponse && erro.status === 404) {
          this.dias.set([]);
        } else {
          this.erro.set(mensagemDeErro(erro));
        }

        this.carregando.set(false);
      },
    });
  }
}
