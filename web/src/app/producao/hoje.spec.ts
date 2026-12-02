import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { registerLocaleData } from '@angular/common';
import localeEs from '@angular/common/locales/es';
import { provideRouter } from '@angular/router';
import { DiaProducao } from '../api/modelos';
import { configuracao, dia, sabor } from './exemplos.spec-helper';
import { trocarIdioma } from '../idioma/idioma';
import { Hoje, lerTemperatura, proximoPasso } from './hoje';

registerLocaleData(localeEs);

const diaAberto = dia();

describe('Hoje', () => {
  let fixture: ComponentFixture<Hoje>;
  let http: HttpTestingController;

  const tela = (): HTMLElement => fixture.nativeElement as HTMLElement;

  async function abrirTela(dia: DiaProducao | null): Promise<void> {
    fixture = TestBed.createComponent(Hoje);
    fixture.detectChanges();
    http.expectOne('/api/producao/configuracao').flush(configuracao);
    http.expectOne('/api/producao/hoje').flush({ data: '2026-11-12', dia });
    await fixture.whenStable();
    fixture.detectChanges();
  }

  function digitar(rotulo: string, valor: string): void {
    const campo = tela().querySelector<HTMLInputElement>(
      `input[aria-label="Temperatura de ${rotulo}"]`,
    );
    if (!campo) {
      throw new Error(`Campo de ${rotulo} não encontrado`);
    }

    campo.value = valor;
    campo.dispatchEvent(new Event('input'));
  }

  function enviar(): void {
    tela().querySelector<HTMLFormElement>('form')?.dispatchEvent(new Event('submit'));
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [Hoje],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: LOCALE_ID, useValue: 'es-ES' },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sem dia aberto, mostra um campo por equipamento configurado', async () => {
    await abrirTela(null);

    expect(tela().textContent).toContain('Abrir la producción');
    expect(tela().querySelectorAll('input').length).toBe(3);
    expect(tela().textContent?.toLowerCase()).toContain('noviembre');
  });

  it('abre o dia com as temperaturas, aceitando vírgula ou ponto', async () => {
    await abrirTela(null);
    digitar('Cámara', '-19,5');
    digitar('Arcón', '-26');
    digitar('Nevera', '4.2');

    enviar();
    const requisicao = http.expectOne({ method: 'POST', url: '/api/dias-producao' });
    expect(requisicao.request.body).toEqual({
      temperaturas: [
        { equipamento: 'Cámara', celsius: -19.5 },
        { equipamento: 'Arcón', celsius: -26 },
        { equipamento: 'Nevera', celsius: 4.2 },
      ],
    });
    requisicao.flush(diaAberto);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(tela().querySelector('[data-testid="lote"]')?.textContent).toBe('L316');
  });

  it('não envia com temperatura faltando ou fora do intervalo', async () => {
    await abrirTela(null);
    digitar('Cámara', '-19');
    digitar('Arcón', 'muito frio');

    enviar();

    http.expectNone({ method: 'POST', url: '/api/dias-producao' });
  });

  it('mostra a mensagem que a API devolve', async () => {
    await abrirTela(null);
    digitar('Cámara', '-19');
    digitar('Arcón', '-26');
    digitar('Nevera', '4');

    enviar();
    http
      .expectOne({ method: 'POST', url: '/api/dias-producao' })
      .flush(
        { detail: 'Falta a temperatura de: Nevera.' },
        { status: 400, statusText: 'Bad Request' },
      );
    await fixture.whenStable();
    fixture.detectChanges();

    expect(tela().querySelector('[role="alert"]')?.textContent).toContain(
      'Falta a temperatura de: Nevera.',
    );
  });

  it('com o dia aberto, mostra lote, validade, palito e os avisos', async () => {
    await abrirTela(diaAberto);

    expect(tela().querySelector('form')).toBeNull();
    expect(tela().textContent).toContain('L316');
    expect(tela().textContent).toContain('11/2027');
    expect(tela().textContent).toContain('-19,5 °C');
    expect(tela().textContent).toContain('BSE 25-5337/035');
    expect(tela().textContent).toContain('Embalaje sin lote registrado.');
  });

  it('se outro aparelho abriu o dia antes, carrega o dia em vez de mostrar erro', async () => {
    await abrirTela(null);
    digitar('Cámara', '-19');
    digitar('Arcón', '-26');
    digitar('Nevera', '4');

    enviar();
    http
      .expectOne({ method: 'POST', url: '/api/dias-producao' })
      .flush(
        { detail: 'Já existe um dia de produção em 12/11/2026.' },
        { status: 409, statusText: 'Conflict' },
      );
    http.expectOne('/api/producao/configuracao').flush(configuracao);
    http.expectOne('/api/producao/hoje').flush({ data: '2026-11-12', dia: diaAberto });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(tela().querySelector('[data-testid="lote"]')?.textContent).toBe('L316');
    expect(tela().querySelector('[role="alert"]')).toBeNull();
  });

  it('lista os sabores do dia: o em andamento com "Continuar", o terminado com o producido', async () => {
    await abrirTela(
      dia({
        sabores: [
          sabor({
            numero: 1,
            status: 'Finalizado',
            quantidadeProduzida: 147,
            pasteurizacao: 'Feita',
          }),
          sabor({
            numero: 2,
            nomeReceita: 'Maracuyá',
            quantidadeDeReceitas: 1,
            rendimentoPrevisto: 25,
          }),
        ],
      }),
    );

    const terminado = tela().querySelector('[data-testid="sabor-1"]');
    const emCurso = tela().querySelector('[data-testid="sabor-2"]');
    expect(terminado?.textContent).toContain('Salieron 147 paletas');
    expect(terminado?.textContent).toContain('Terminado');
    expect(emCurso?.textContent).toContain('1 receta');
    expect(emCurso?.querySelector('a')?.getAttribute('href')).toBe('/sabores/2');
    expect(tela().querySelector('a[href="/sabores/nuevo"]')).not.toBeNull();
  });

  it('com o dia fechado, não oferece "Nuevo sabor" e oferece os relatórios', async () => {
    await abrirTela(dia({ status: 'Fechado', itensLimpos: ['Mesas', 'Báscula'] }));

    expect(tela().querySelector('a[href="/sabores/nuevo"]')).toBeNull();
    expect(tela().querySelector('[data-testid="dia-cerrado"]')?.textContent).toContain(
      'Mesas, Báscula',
    );
    expect(
      tela().querySelector('a[href="/api/dias-producao/2026-11-12/relatorio.pdf"]'),
    ).not.toBeNull();
    expect(
      tela().querySelector('a[href="/api/dias-producao/2026-11-12/relatorio.xlsx"]'),
    ).not.toBeNull();
  });

  it('"Cerrar el día" fica bloqueado com sabor em andamento e diz qual', async () => {
    await abrirTela(dia({ sabores: [sabor({ nomeReceita: 'Coco', status: 'EmAndamento' })] }));

    expect(tela().querySelector('a[href="/cerrar"]')).toBeNull();
    expect(tela().querySelector('[data-testid="falta-terminar"]')?.textContent).toContain('Coco');
  });

  it('cada sabor em andamento diz o próximo passo e leva até ele', async () => {
    await abrirTela(
      dia({
        sabores: [
          sabor({ numero: 1, nomeReceita: 'Coco', pasteuriza: true, pasteurizacao: 'Pendente' }),
          sabor({
            numero: 2,
            nomeReceita: 'Maracuyá',
            pasteuriza: false,
            pasteurizacao: 'NaoSeAplica',
            statusPh: 'Pendente',
          }),
        ],
      }),
    );

    const coco = tela().querySelector('[data-testid="sabor-1"]');
    const maracuya = tela().querySelector('[data-testid="sabor-2"]');
    expect(coco?.textContent).toContain('Siguiente paso: marcar la pasteurización');
    expect(maracuya?.textContent).toContain('Siguiente paso: medir el pH');
    expect(maracuya?.querySelector('a')?.textContent?.trim()).toBe('Medir el pH');
  });

  it('proximoPasso segue a ordem da leva: pasteurização ou pH, depois contar as paletas', () => {
    expect(proximoPasso(sabor({ pasteuriza: true, pasteurizacao: 'Pendente' })).botao).toBe(
      'Pasteurización',
    );
    expect(proximoPasso(sabor({ pasteuriza: true, pasteurizacao: 'NaoFeita' })).botao).toBe(
      'Terminar sabor',
    );
    expect(proximoPasso(sabor({ pasteuriza: false, statusPh: 'Pendente' })).botao).toBe(
      'Medir el pH',
    );
    expect(proximoPasso(sabor({ pasteuriza: false, statusPh: 'Medido' })).botao).toBe(
      'Terminar sabor',
    );
  });

  it('sem nenhum sabor, o botão principal é começar o primeiro e não há "Cerrar el día"', async () => {
    await abrirTela(dia({ sabores: [] }));

    expect(tela().querySelector('a[href="/sabores/nuevo"]')?.textContent?.trim()).toBe(
      'Empezar un sabor',
    );
    expect(tela().querySelector('a[href="/cerrar"]')).toBeNull();
  });

  it('"Cerrar el día" leva à limpeza quando todos os sabores terminaram', async () => {
    await abrirTela(dia({ sabores: [sabor({ status: 'Finalizado', quantidadeProduzida: 147 })] }));

    expect(tela().querySelector('a[href="/cerrar"]')).not.toBeNull();
  });

  it('em português, a tela muda na hora, com data e números do Brasil', async () => {
    await abrirTela(
      dia({ sabores: [sabor({ numero: 1, pasteuriza: false, statusPh: 'Pendente' })] }),
    );
    expect(tela().textContent).toContain('Producción de hoy');

    trocarIdioma('pt-BR');
    fixture.detectChanges();

    expect(tela().textContent).toContain('Produção de hoje');
    expect(tela().textContent).toContain('Próximo passo: medir o pH');
    expect(tela().textContent?.toLowerCase()).toContain('novembro');
    expect(tela().textContent).toContain('-19,5 °C');
    trocarIdioma('es');
  });

  it('ao voltar de um sabor terminado, mostra o aviso uma vez e o tira do histórico', async () => {
    history.replaceState({ aviso: 'Coco terminado: 147 paletas.' }, '');

    await abrirTela(diaAberto);

    expect(tela().querySelector('.aviso-ok[role="status"]')?.textContent).toContain(
      'Coco terminado: 147 paletas.',
    );
    expect((history.state as { aviso?: string }).aviso).toBeUndefined();
  });

  it('lerTemperatura troca a vírgula por ponto', () => {
    expect(lerTemperatura(' -19,5 ')).toBe(-19.5);
    expect(lerTemperatura('4.2')).toBe(4.2);
  });
});
