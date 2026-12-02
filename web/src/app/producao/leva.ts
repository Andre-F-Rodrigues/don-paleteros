import { DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable, forkJoin } from 'rxjs';
import { mensagemDeErro } from '../api/erros';
import { DiaProducao, SaborProduzido } from '../api/modelos';
import { locale, textos } from '../idioma/idioma';
import { EstadoDeVolta } from './estado-de-volta';
import { proximoPasso } from './hoje';
import { ProducaoService } from './producao.service';
import { MINIMO_DA_JUSTIFICATIVA, PH_MAXIMO, lerNumero } from './textos';

/**
 * Uma leva, em três passos numerados, na ordem em que acontecem: ① os lotes (escolhidos ao começar),
 * ② a pasteurização ou o pH, ③ quantas paletas saíram. O passo da vez fica em destaque; os feitos, com ✓ e
 * "Corregir". Depois de guardar, um aviso verde diz o que ficou registrado.
 */
@Component({
  selector: 'app-leva',
  imports: [
    DecimalPipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
    RouterLink,
  ],
  template: `
    @let t = textos().tanda;
    @let comum = textos().comum;
    @if (carregando()) {
      <div class="centro"><mat-spinner diameter="48" [attr.aria-label]="comum.cargando" /></div>
    } @else if (sabor(); as s) {
      <header>
        <p class="chapeu">{{ s.status === 'Finalizado' ? t.saborTerminado : t.saborEmCurso }}</p>
        <h1>{{ s.nomeReceita }}</h1>
        <p class="resumo">
          {{ comum.receitas(s.quantidadeDeReceitas) }} · {{ t.previsto }}
          <strong class="numero">{{ s.rendimentoPrevisto }}</strong> {{ t.paletas }}
        </p>
      </header>

      @if (aviso(); as mensagem) {
        <p class="aviso-ok" role="status">✓ {{ mensagem }}</p>
      }

      <ol class="passos">
        <!-- ① Os lotes: escolhidos ao começar o sabor, ficam aqui para conferir. -->
        <li class="passo feito">
          <span class="marca" [attr.aria-label]="t.feito">✓</span>
          <div class="corpo">
            <p class="numero-do-passo">{{ t.passo(1) }}</p>
            <h2>{{ t.passoLotes }}</h2>
            <ul class="lista">
              @for (l of s.lotes; track l.ingredienteId) {
                <li>
                  <span>{{ l.ingrediente }}</span>
                  <span class="numero">{{
                    l.semLote
                      ? comum.semLote
                      : l.codigo + ' (' + comum.caducidadeCurta(l.validade ?? '') + ')'
                  }}</span>
                </li>
              }
            </ul>
          </div>
        </li>

        <!-- ② Pasteurização (receitas que pasteurizam) ou pH (as que não). -->
        <li class="passo" [class.feito]="checklistFeito()" [class.atual]="!checklistFeito()">
          <span class="marca" [attr.aria-label]="checklistFeito() ? t.feito : null">{{
            checklistFeito() ? '✓' : '2'
          }}</span>
          <div class="corpo">
            <p class="numero-do-passo">{{ t.passo(2) }}</p>
            @if (s.pasteuriza) {
              <h2>{{ t.pasteurizacion }}</h2>
              @if (s.pasteurizacao === 'Pendente' || corrigindo()) {
                @if (!semPasteurizar()) {
                  <div class="acoes">
                    <button
                      mat-flat-button
                      class="botao-grande"
                      type="button"
                      [disabled]="salvando()"
                      (click)="pasteurizacaoFeita()"
                    >
                      {{ t.pasteurizacionHecha(padrao()) }}
                    </button>
                    <button
                      mat-stroked-button
                      class="botao-grande"
                      type="button"
                      (click)="semPasteurizar.set(true)"
                    >
                      {{ t.noSePudoPasteurizar }}
                    </button>
                  </div>
                } @else {
                  <mat-form-field appearance="outline" class="campo-largo">
                    <mat-label>{{ t.porQueNoPasteurizo }}</mat-label>
                    <textarea
                      matInput
                      [formControl]="motivo"
                      rows="3"
                      [attr.aria-label]="t.motivoSemPasteurizar"
                    ></textarea>
                    <mat-hint [class.falta]="motivoDigitado().trim().length < minimo">{{
                      t.caracteres(motivoDigitado().trim().length, minimo)
                    }}</mat-hint>
                  </mat-form-field>
                  <div class="acoes">
                    <button
                      mat-flat-button
                      class="botao-grande"
                      type="button"
                      [disabled]="salvando()"
                      (click)="salvarSemPasteurizar()"
                    >
                      {{ t.guardarMotivo }}
                    </button>
                    <button
                      mat-stroked-button
                      class="botao-grande"
                      type="button"
                      (click)="semPasteurizar.set(false)"
                    >
                      {{ comum.cancelar }}
                    </button>
                  </div>
                }
              } @else {
                <p class="registrado" data-testid="estado-checklist">
                  @if (s.pasteurizacao === 'Feita') {
                    {{ t.pasteurizacionHecha(padrao()) }}.
                  } @else {
                    {{ t.sinPasteurizarMotivo(s.motivoSemPasteurizacao) }}
                  }
                </p>
                @if (s.status === 'EmAndamento') {
                  <button mat-stroked-button type="button" (click)="corrigir()">
                    {{ t.corregir }}
                  </button>
                }
              }
            } @else {
              <h2>pH</h2>
              @if (s.statusPh === 'Pendente' || corrigindo()) {
                @if (!phNaoMedido()) {
                  <mat-form-field appearance="outline" class="campo-ph">
                    <mat-label>{{ t.phMedido }}</mat-label>
                    <input
                      matInput
                      class="numero"
                      [formControl]="ph"
                      inputmode="decimal"
                      autocomplete="off"
                      [attr.aria-label]="t.phMedido"
                    />
                    <mat-hint [class.falta]="phAcimaDoLimite()">{{
                      t.debeSer((phMaximo | number: '1.1-1' : locale()) ?? '')
                    }}</mat-hint>
                  </mat-form-field>
                }
                @if (phNaoMedido() || phAcimaDoLimite()) {
                  <mat-form-field appearance="outline" class="campo-largo">
                    <mat-label>{{
                      phNaoMedido()
                        ? t.porQueNoMidio
                        : t.phSupera((phMaximo | number: '1.1-1' : locale()) ?? '')
                    }}</mat-label>
                    <textarea
                      matInput
                      [formControl]="justificativa"
                      rows="3"
                      [attr.aria-label]="t.justificacionPh"
                    ></textarea>
                    <mat-hint [class.falta]="justificativaDigitada().trim().length < minimo">{{
                      t.caracteres(justificativaDigitada().trim().length, minimo)
                    }}</mat-hint>
                  </mat-form-field>
                }
                <div class="acoes">
                  <button
                    mat-flat-button
                    class="botao-grande"
                    type="button"
                    [disabled]="salvando()"
                    (click)="salvarPh()"
                  >
                    {{ t.guardarPh }}
                  </button>
                  <button
                    mat-stroked-button
                    class="botao-grande"
                    type="button"
                    (click)="phNaoMedido.set(!phNaoMedido())"
                  >
                    {{ phNaoMedido() ? t.escribirPh : t.noSeMidio }}
                  </button>
                </div>
              } @else {
                <p class="registrado" data-testid="estado-checklist">
                  @if (s.statusPh === 'Medido') {
                    pH {{ s.ph | number: '1.1-2' : locale() }}
                    @if (s.justificativaPh) {
                      · {{ s.justificativaPh }}
                    }
                  } @else {
                    {{ t.phNoMedido(s.justificativaPh) }}
                  }
                </p>
                @if (s.status === 'EmAndamento') {
                  <button mat-stroked-button type="button" (click)="corrigir()">
                    {{ t.corregir }}
                  </button>
                }
              }
            }
            @if (!checklistFeito() && erroAoSalvar(); as mensagem) {
              <p class="erro" role="alert">{{ mensagem }}</p>
            }
          </div>
        </li>

        <!-- ③ Quantas paletas saíram: só depois do passo 2. -->
        <li
          class="passo"
          [class.feito]="s.status === 'Finalizado'"
          [class.atual]="checklistFeito() && s.status === 'EmAndamento'"
          [class.espera]="!checklistFeito() && s.status === 'EmAndamento'"
        >
          <span class="marca" [attr.aria-label]="s.status === 'Finalizado' ? t.feito : null">{{
            s.status === 'Finalizado' ? '✓' : '3'
          }}</span>
          <div class="corpo">
            <p class="numero-do-passo">{{ t.passo(3) }}</p>
            @if (s.status === 'Finalizado') {
              <h2>{{ t.passoContar }}</h2>
              <p class="registrado">{{ t.terminadoPaletas(s.quantidadeProduzida) }}</p>
            } @else if (checklistFeito()) {
              <h2>{{ t.cuantasSalieron }}</h2>
              <mat-form-field appearance="outline" class="campo-quantidade">
                <mat-label>{{ t.paletasProducidas }}</mat-label>
                <input
                  matInput
                  class="numero"
                  [formControl]="quantidade"
                  inputmode="numeric"
                  autocomplete="off"
                  [attr.aria-label]="t.paletasProducidas"
                />
                <mat-hint>{{ t.previstoN(s.rendimentoPrevisto) }}</mat-hint>
              </mat-form-field>
            } @else {
              <h2>{{ t.passoContar }}</h2>
              <p class="suave">{{ t.primero(proximo(s).texto) }}</p>
            }
          </div>
        </li>
      </ol>

      @if (s.status === 'EmAndamento' && checklistFeito()) {
        <div class="barra-de-acao">
          @if (erroAoSalvar(); as mensagem) {
            <p class="erro" role="alert">{{ mensagem }}</p>
          }
          <button
            mat-flat-button
            class="botao-grande largo"
            type="button"
            [disabled]="salvando()"
            (click)="finalizar()"
          >
            {{ t.terminarSabor }}
          </button>
        </div>
      }
      <a mat-stroked-button class="botao-grande voltar" routerLink="/">{{ t.volverAHoy }}</a>
    } @else {
      <p class="erro" role="alert">{{ erro() ?? t.noEncontrada }}</p>
      <a mat-stroked-button class="botao-grande" routerLink="/">{{ comum.volver }}</a>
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
      font-size: 1.25rem;
      margin: 0 0 10px;
    }
    .resumo {
      margin: 4px 0 16px;
      font-size: 1.15rem;
      color: var(--dp-texto-suave);
    }
    .aviso-ok {
      margin-bottom: 16px;
    }
    .suave {
      margin: 0;
      color: var(--dp-texto-suave);
    }

    /* Os passos: um número (ou ✓) na frente, o conteúdo ao lado. */
    .passos {
      list-style: none;
      margin: 0;
      padding: 0;
      display: grid;
      gap: 12px;
    }
    .passo {
      display: flex;
      gap: 14px;
      padding: 16px;
      border: 1.5px solid var(--dp-borda);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
    }
    .passo.atual {
      border: 2.5px solid var(--dp-verde);
    }
    .passo.espera {
      background: transparent;
    }
    .marca {
      flex: none;
      display: grid;
      place-items: center;
      width: 40px;
      height: 40px;
      border-radius: 50%;
      border: 2px solid var(--dp-borda);
      color: var(--dp-texto-suave);
      font-weight: 700;
      font-size: 1.15rem;
    }
    .atual .marca {
      border-color: var(--dp-verde);
      background: var(--dp-verde);
      color: var(--dp-branco);
    }
    .feito .marca {
      border-color: var(--dp-kiwi);
      background: var(--dp-kiwi-fundo);
      color: var(--dp-kiwi);
    }
    .corpo {
      flex: 1;
      min-width: 0;
    }
    .numero-do-passo {
      margin: 0;
      font-size: 0.95rem;
      color: var(--dp-texto-suave);
    }
    .lista {
      list-style: none;
      margin: 0;
      padding: 0;
    }
    .lista li {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: 4px 12px;
      padding: 6px 0;
      border-bottom: 1px solid var(--dp-verde-claro);
    }
    .lista li:last-child {
      border-bottom: 0;
    }
    .registrado {
      margin: 0 0 10px;
      font-size: 1.15rem;
      font-weight: 700;
      color: var(--dp-kiwi);
    }
    .acoes {
      display: flex;
      flex-wrap: wrap;
      gap: 12px;
      align-items: center;
    }
    .largo {
      display: flex;
      width: 100%;
    }
    /* Campo de texto na largura toda. Não é o .largo dos botões: display flex quebra o mat-form-field (o rótulo
       subia por cima da dica do campo de cima). */
    .campo-largo {
      width: 100%;
    }
    .campo-ph,
    .campo-quantidade {
      width: min(100%, 260px);
    }
    /* Só o número digitado fica grande: aumentar a fonte do campo inteiro aumentava também a dica embaixo, que
       passava por cima do rótulo do campo seguinte (a justificativa). */
    .campo-ph input,
    .campo-quantidade input {
      font-size: 1.5rem;
    }
    .falta {
      color: var(--dp-fresa);
      font-weight: 700;
    }
    .erro {
      margin: 12px 0 0;
    }
    .voltar {
      margin-top: 16px;
    }
  `,
})
export class Leva implements OnInit {
  private readonly producao = inject(ProducaoService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);

  protected readonly textos = textos;
  protected readonly locale = locale;
  protected readonly proximo = proximoPasso;
  protected readonly minimo = MINIMO_DA_JUSTIFICATIVA;
  protected readonly phMaximo = PH_MAXIMO;

  protected readonly carregando = signal(true);
  protected readonly erro = signal<string | null>(null);
  protected readonly sabor = signal<SaborProduzido | null>(null);
  protected readonly padrao = signal('');
  private data = '';
  private numero = 0;

  protected readonly salvando = signal(false);
  protected readonly erroAoSalvar = signal<string | null>(null);
  protected readonly aviso = signal<string | null>(null);
  protected readonly corrigindo = signal(false);
  protected readonly semPasteurizar = signal(false);
  protected readonly phNaoMedido = signal(false);

  protected readonly motivo = new FormControl('', { nonNullable: true });
  protected readonly ph = new FormControl('', { nonNullable: true });
  protected readonly justificativa = new FormControl('', { nonNullable: true });
  protected readonly quantidade = new FormControl('', { nonNullable: true });

  protected readonly motivoDigitado = toSignal(this.motivo.valueChanges, { initialValue: '' });
  protected readonly justificativaDigitada = toSignal(this.justificativa.valueChanges, {
    initialValue: '',
  });
  private readonly phDigitado = toSignal(this.ph.valueChanges, { initialValue: '' });

  /** Assim que o número digitado passa do limite, a justificativa aparece: nada de surpresa ao guardar. */
  protected readonly phAcimaDoLimite = computed(() => {
    const valor = lerNumero(this.phDigitado());
    return Number.isFinite(valor) && valor > PH_MAXIMO;
  });

  protected readonly checklistFeito = computed(() => {
    const s = this.sabor();
    if (!s || this.corrigindo()) {
      return false;
    }

    return s.pasteuriza
      ? s.pasteurizacao === 'Feita' || s.pasteurizacao === 'NaoFeita'
      : s.statusPh === 'Medido' || s.statusPh === 'NaoMedido';
  });

  ngOnInit(): void {
    this.numero = Number(this.rota.snapshot.paramMap.get('numero'));
    forkJoin({ hoje: this.producao.hoje(), configuracao: this.producao.configuracao() }).subscribe({
      next: ({ hoje, configuracao }) => {
        this.data = hoje.data;
        this.padrao.set(configuracao.pasteurizacaoPadrao);
        this.sabor.set(hoje.dia?.sabores.find((s) => s.numero === this.numero) ?? null);
        this.carregando.set(false);
      },
      error: (erro: unknown) => {
        this.erro.set(mensagemDeErro(erro));
        this.carregando.set(false);
      },
    });
  }

  protected corrigir(): void {
    this.aviso.set(null);
    this.corrigindo.set(true);
    this.semPasteurizar.set(false);
    this.phNaoMedido.set(false);
  }

  protected pasteurizacaoFeita(): void {
    this.salvar(this.producao.registrarPasteurizacao(this.data, this.numero, true), () =>
      this.aviso.set(textos().tanda.pasteurizacionRegistrada),
    );
  }

  protected salvarSemPasteurizar(): void {
    const motivo = this.motivo.value.trim();
    if (motivo.length < MINIMO_DA_JUSTIFICATIVA) {
      this.erroAoSalvar.set(textos().tanda.motivoCurto(MINIMO_DA_JUSTIFICATIVA));
      return;
    }

    this.salvar(this.producao.registrarPasteurizacao(this.data, this.numero, false, motivo), () =>
      this.aviso.set(textos().tanda.pasteurizacionRegistrada),
    );
  }

  protected salvarPh(): void {
    const justificativa = this.justificativa.value.trim();
    const avisar = (): void => this.aviso.set(textos().tanda.phGuardado);
    if (this.phNaoMedido()) {
      if (justificativa.length < MINIMO_DA_JUSTIFICATIVA) {
        this.erroAoSalvar.set(textos().tanda.phNaoMedidoCurto(MINIMO_DA_JUSTIFICATIVA));
        return;
      }

      this.salvar(this.producao.registrarPh(this.data, this.numero, null, justificativa), avisar);
      return;
    }

    const valor = lerNumero(this.ph.value);
    if (!Number.isFinite(valor) || valor < 0 || valor > 14) {
      this.erroAoSalvar.set(textos().tanda.phInvalido);
      return;
    }

    if (valor > PH_MAXIMO && justificativa.length < MINIMO_DA_JUSTIFICATIVA) {
      // "5,5", como no resto da tela, e não o "5.5" do JavaScript.
      const limite = PH_MAXIMO.toLocaleString(locale(), { minimumFractionDigits: 1 });
      this.erroAoSalvar.set(textos().tanda.phAcimaCurto(limite, MINIMO_DA_JUSTIFICATIVA));
      return;
    }

    this.salvar(
      this.producao.registrarPh(
        this.data,
        this.numero,
        valor,
        valor > PH_MAXIMO ? justificativa : undefined,
      ),
      avisar,
    );
  }

  protected finalizar(): void {
    const texto = this.quantidade.value.trim();
    const quantidade = Number(texto);
    if (!/^\d+$/.test(texto) || quantidade <= 0) {
      this.erroAoSalvar.set(textos().tanda.quantidadeInvalida);
      return;
    }

    this.salvar(this.producao.finalizarSabor(this.data, this.numero, quantidade), () => {
      const s = this.sabor();
      const estado: EstadoDeVolta = {
        aviso: textos().hoy.terminadoAviso(s?.nomeReceita ?? '', quantidade),
      };
      void this.router.navigate(['/'], { state: estado });
    });
  }

  private salvar(chamada: Observable<DiaProducao>, depois?: () => void): void {
    this.salvando.set(true);
    this.erroAoSalvar.set(null);
    this.aviso.set(null);
    chamada.subscribe({
      next: (dia) => {
        this.sabor.set(dia.sabores.find((s) => s.numero === this.numero) ?? null);
        this.corrigindo.set(false);
        this.salvando.set(false);
        depois?.();
      },
      error: (erro: unknown) => {
        this.erroAoSalvar.set(mensagemDeErro(erro));
        this.salvando.set(false);
      },
    });
  }
}
