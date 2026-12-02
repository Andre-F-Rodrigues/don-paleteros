import { registerLocaleData } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import localeEs from '@angular/common/locales/es';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { SaborProduzido } from '../api/modelos';
import { configuracao, dia, sabor } from './exemplos.spec-helper';
import { Leva } from './leva';

registerLocaleData(localeEs);

const MOTIVO = 'La pasteurizadora se rompió por la mañana';

const maracuya = (campos: Partial<SaborProduzido> = {}): SaborProduzido =>
  sabor({
    numero: 2,
    nomeReceita: 'Maracuyá',
    pasteuriza: false,
    pasteurizacao: 'NaoSeAplica',
    statusPh: 'Pendente',
    ...campos,
  });

describe('Leva', () => {
  let fixture: ComponentFixture<Leva>;
  let http: HttpTestingController;
  let numeroNaRota = 1;

  const tela = (): HTMLElement => fixture.nativeElement as HTMLElement;

  async function atualizar(): Promise<void> {
    await fixture.whenStable();
    fixture.detectChanges();
  }

  async function abrirTela(numero: number, s: SaborProduzido): Promise<void> {
    numeroNaRota = numero;
    fixture = TestBed.createComponent(Leva);
    fixture.detectChanges();
    http.expectOne('/api/producao/hoje').flush({ data: '2026-11-12', dia: dia({ sabores: [s] }) });
    http.expectOne('/api/producao/configuracao').flush(configuracao);
    await atualizar();
  }

  function botao(texto: string): HTMLButtonElement {
    const encontrado = [...tela().querySelectorAll('button')].find((b) =>
      b.textContent?.trim().startsWith(texto),
    );
    if (!encontrado) {
      throw new Error(`Botão "${texto}" não encontrado`);
    }

    return encontrado;
  }

  function escrever(rotulo: string, valor: string): void {
    const campo = tela().querySelector<HTMLInputElement | HTMLTextAreaElement>(
      `[aria-label="${rotulo}"]`,
    );
    if (!campo) {
      throw new Error(`Campo "${rotulo}" não encontrado`);
    }

    campo.value = valor;
    campo.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [Leva],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: LOCALE_ID, useValue: 'es-ES' },
        // Depois do provideRouter, para valer este: a rota /sabores/:numero com o número do teste.
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              get paramMap() {
                return convertToParamMap({ numero: String(numeroNaRota) });
              },
            },
          },
        },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('pasteurização feita com o padrão do appsettings libera o "Terminar sabor"', async () => {
    await abrirTela(1, sabor());
    expect(tela().textContent).not.toContain('¿Cuántas paletas salieron?');

    botao('Pasteurización hecha (45 min, 85 °C)').click();
    const requisicao = http.expectOne({
      method: 'POST',
      url: '/api/dias-producao/2026-11-12/sabores/1/pasteurizacao',
    });
    expect(requisicao.request.body).toEqual({ feita: true, motivo: undefined });
    requisicao.flush(dia({ sabores: [sabor({ pasteurizacao: 'Feita' })] }));
    await atualizar();

    expect(tela().querySelector('[data-testid="estado-checklist"]')?.textContent).toContain(
      'Pasteurización hecha',
    );
    expect(tela().textContent).toContain('¿Cuántas paletas salieron?');
  });

  it('sem pasteurizar, um motivo curto não chega a ir para a API', async () => {
    await abrirTela(1, sabor());
    botao('No se pudo pasteurizar').click();
    fixture.detectChanges();

    escrever('Motivo sin pasteurizar', 'se rompió');
    botao('Guardar motivo').click();
    fixture.detectChanges();

    http.expectNone({ method: 'POST' });
    expect(tela().querySelector('[role="alert"]')?.textContent).toContain('al menos 20 caracteres');
  });

  it('sem pasteurizar, com motivo de 20 caracteres ou mais, registra', async () => {
    await abrirTela(1, sabor());
    botao('No se pudo pasteurizar').click();
    fixture.detectChanges();

    escrever('Motivo sin pasteurizar', `  ${MOTIVO}  `);
    botao('Guardar motivo').click();
    const requisicao = http.expectOne({
      method: 'POST',
      url: '/api/dias-producao/2026-11-12/sabores/1/pasteurizacao',
    });
    expect(requisicao.request.body).toEqual({ feita: false, motivo: MOTIVO });
    requisicao.flush(
      dia({ sabores: [sabor({ pasteurizacao: 'NaoFeita', motivoSemPasteurizacao: MOTIVO })] }),
    );
    await atualizar();

    expect(tela().querySelector('[data-testid="estado-checklist"]')?.textContent).toContain(MOTIVO);
  });

  it('pH até 5,5 vai sem justificativa, aceitando vírgula', async () => {
    await abrirTela(2, maracuya());

    escrever('pH medido', '4,1');
    expect(tela().querySelector('[aria-label="Justificación del pH"]')).toBeNull();
    botao('Guardar pH').click();

    const requisicao = http.expectOne({
      method: 'POST',
      url: '/api/dias-producao/2026-11-12/sabores/2/ph',
    });
    expect(requisicao.request.body).toEqual({ ph: 4.1, justificativa: undefined });
    requisicao.flush(dia({ sabores: [maracuya({ statusPh: 'Medido', ph: 4.1 })] }));
    await atualizar();

    expect(tela().querySelector('[data-testid="estado-checklist"]')?.textContent).toContain(
      'pH 4,1',
    );
  });

  it('pH acima de 5,5 faz aparecer a justificativa e a exige', async () => {
    await abrirTela(2, maracuya());

    escrever('pH medido', '5,8');
    expect(tela().querySelector('[aria-label="Justificación del pH"]')).not.toBeNull();
    botao('Guardar pH').click();
    fixture.detectChanges();
    http.expectNone({ method: 'POST' });
    expect(tela().querySelector('[role="alert"]')?.textContent).toContain('El pH supera 5,5');

    escrever('Justificación del pH', 'Pulpa nueva, comprobado con el proveedor');
    botao('Guardar pH').click();
    const requisicao = http.expectOne({
      method: 'POST',
      url: '/api/dias-producao/2026-11-12/sabores/2/ph',
    });
    expect(requisicao.request.body).toEqual({
      ph: 5.8,
      justificativa: 'Pulpa nueva, comprobado con el proveedor',
    });
    requisicao.flush(
      dia({ sabores: [maracuya({ statusPh: 'Medido', ph: 5.8, justificativaPh: 'Pulpa nueva' })] }),
    );
    await atualizar();
  });

  it('"No se midió" manda pH nulo com a justificativa', async () => {
    await abrirTela(2, maracuya());

    botao('No se midió').click();
    fixture.detectChanges();
    escrever('Justificación del pH', 'El medidor de pH estaba sin batería');
    botao('Guardar pH').click();

    const requisicao = http.expectOne({
      method: 'POST',
      url: '/api/dias-producao/2026-11-12/sabores/2/ph',
    });
    expect(requisicao.request.body).toEqual({
      ph: null,
      justificativa: 'El medidor de pH estaba sin batería',
    });
    requisicao.flush(
      dia({
        sabores: [
          maracuya({
            statusPh: 'NaoMedido',
            justificativaPh: 'El medidor de pH estaba sin batería',
          }),
        ],
      }),
    );
    await atualizar();
  });

  it('mostra os três passos: lotes feito, o checklist em destaque e "contar" esperando por ele', async () => {
    await abrirTela(1, sabor());

    const passos = [...tela().querySelectorAll('ol.passos > li')];
    expect(passos.map((p) => p.classList.contains('feito'))).toEqual([true, false, false]);
    expect(passos[1].classList.contains('atual')).toBe(true);
    expect(passos[2].textContent).toContain('Primero: marcar la pasteurización.');
  });

  it('depois de guardar, diz em verde o que ficou registrado e passa o destaque para o passo 3', async () => {
    await abrirTela(1, sabor());

    botao('Pasteurización hecha').click();
    http
      .expectOne({ method: 'POST', url: '/api/dias-producao/2026-11-12/sabores/1/pasteurizacao' })
      .flush(dia({ sabores: [sabor({ pasteurizacao: 'Feita' })] }));
    await atualizar();

    expect(tela().querySelector('.aviso-ok[role="status"]')?.textContent).toContain(
      'Pasteurización registrada.',
    );
    const passos = [...tela().querySelectorAll('ol.passos > li')];
    expect(passos[1].classList.contains('feito')).toBe(true);
    expect(passos[2].classList.contains('atual')).toBe(true);
  });

  it('a contagem da justificativa fica vermelha até chegar ao mínimo', async () => {
    await abrirTela(2, maracuya());

    escrever('pH medido', '6');
    // O aviso do limite também fica vermelho: o pH passou de 5,5.
    expect(tela().querySelector('mat-hint.falta')?.textContent).toContain('Debe ser 5,5 o menos.');

    escrever('Justificación del pH', 'corto');
    const curta = [...tela().querySelectorAll('mat-hint')].find((h) =>
      h.textContent?.includes('caracteres'),
    );
    expect(curta?.textContent).toContain('5 de 20 caracteres');
    expect(curta?.classList.contains('falta')).toBe(true);

    escrever('Justificación del pH', 'Pulpa nueva, comprobado con el proveedor');
    const contagem = [...tela().querySelectorAll('mat-hint')].find((h) =>
      h.textContent?.includes('caracteres'),
    );
    expect(contagem?.textContent).toContain('40 de 20 caracteres');
    expect(contagem?.classList.contains('falta')).toBe(false);
  });

  it('terminar o sabor manda a quantidade real e volta para a produção de hoje', async () => {
    const navegar = vi
      .spyOn(TestBed.inject(Router), 'navigate')
      .mockReturnValue(Promise.resolve(true));
    await abrirTela(1, sabor({ pasteurizacao: 'Feita' }));

    escrever('Paletas producidas', '147');
    botao('Terminar sabor').click();
    const requisicao = http.expectOne({
      method: 'POST',
      url: '/api/dias-producao/2026-11-12/sabores/1/finalizar',
    });
    expect(requisicao.request.body).toEqual({ quantidadeProduzida: 147 });
    requisicao.flush(
      dia({
        sabores: [
          sabor({ pasteurizacao: 'Feita', status: 'Finalizado', quantidadeProduzida: 147 }),
        ],
      }),
    );
    await atualizar();

    // Volta para "Hoy" dizendo o que terminou.
    expect(navegar).toHaveBeenCalledWith(['/'], {
      state: { aviso: 'Coco terminado: 147 paletas.' },
    });
  });

  it('quantidade que não é um número inteiro positivo não vai para a API', async () => {
    await abrirTela(1, sabor({ pasteurizacao: 'Feita' }));

    escrever('Paletas producidas', '0');
    botao('Terminar sabor').click();
    fixture.detectChanges();

    http.expectNone({ method: 'POST' });
    expect(tela().querySelector('[role="alert"]')?.textContent).toContain('mayor que cero');
  });

  it('a mensagem de erro da API aparece na tela', async () => {
    await abrirTela(1, sabor());

    botao('Pasteurización hecha').click();
    http
      .expectOne({ method: 'POST', url: '/api/dias-producao/2026-11-12/sabores/1/pasteurizacao' })
      .flush(
        { detail: 'O dia 12/11/2026 já está fechado.' },
        { status: 409, statusText: 'Conflict' },
      );
    await atualizar();

    expect(tela().querySelector('[role="alert"]')?.textContent).toContain('já está fechado');
  });

  it('uma leva que não existe no dia mostra o aviso', async () => {
    await abrirTela(9, sabor());

    expect(tela().querySelector('[role="alert"]')?.textContent).toContain(
      'No se encontró esta tanda',
    );
  });
});
