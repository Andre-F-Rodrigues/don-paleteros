import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { DiaProducao } from '../api/modelos';
import { configuracao, dia, sabor } from './exemplos.spec-helper';
import { Fechar } from './fechar';

const limpeza = ['Báscula', 'Mesas', 'Pasteurizador'];

describe('Fechar', () => {
  let fixture: ComponentFixture<Fechar>;
  let http: HttpTestingController;

  const tela = (): HTMLElement => fixture.nativeElement as HTMLElement;

  async function atualizar(): Promise<void> {
    await fixture.whenStable();
    fixture.detectChanges();
  }

  async function abrirTela(
    d: DiaProducao | null = dia({
      sabores: [sabor({ status: 'Finalizado', quantidadeProduzida: 147 })],
    }),
  ): Promise<void> {
    fixture = TestBed.createComponent(Fechar);
    fixture.detectChanges();
    http.expectOne('/api/producao/hoje').flush({ data: '2026-11-12', dia: d });
    http.expectOne('/api/producao/configuracao').flush({ ...configuracao, limpeza });
    await atualizar();
  }

  function botao(texto: string): HTMLButtonElement {
    const encontrado = [...tela().querySelectorAll('button')].find(
      (b) => b.textContent?.trim() === texto,
    );
    if (!encontrado) {
      throw new Error(`Botão "${texto}" não encontrado`);
    }

    return encontrado;
  }

  function caixas(): HTMLInputElement[] {
    return [...tela().querySelectorAll<HTMLInputElement>('input[type="checkbox"]')];
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [Fechar],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('mostra uma caixa por item de limpeza e conta as marcadas', async () => {
    await abrirTela();

    expect(caixas().length).toBe(3);
    expect(tela().querySelector('[data-testid="contagem"]')?.textContent?.trim()).toBe('0 de 3');

    caixas()[0].click();
    caixas()[1].click();
    await atualizar();

    expect(tela().querySelector('[data-testid="contagem"]')?.textContent?.trim()).toBe('2 de 3');
  });

  it('fechar antes da hora não chama a API e diz exatamente o que falta', async () => {
    await abrirTela();
    caixas()[0].click();
    await atualizar();
    expect(tela().querySelector('[role="alert"]')).toBeNull();

    botao('Cerrar el día').click();
    await atualizar();

    http.expectNone({ method: 'POST' });
    expect(tela().querySelector('[role="alert"]')?.textContent).toContain(
      'Faltan: Mesas, Pasteurizador.',
    );
  });

  it('"Todo limpio" marca tudo, e fechar envia a lista e volta para o dia', async () => {
    const navegar = vi
      .spyOn(TestBed.inject(Router), 'navigate')
      .mockReturnValue(Promise.resolve(true));
    await abrirTela();

    botao('Todo limpio').click();
    await atualizar();
    expect(caixas().every((c) => c.checked)).toBe(true);

    botao('Cerrar el día').click();
    const requisicao = http.expectOne({
      method: 'POST',
      url: '/api/dias-producao/2026-11-12/fechar',
    });
    expect(requisicao.request.body).toEqual({ itensLimpos: limpeza });
    requisicao.flush(dia({ status: 'Fechado', itensLimpos: limpeza }));
    await atualizar();

    expect(navegar).toHaveBeenCalledWith(['/'], {
      state: { aviso: 'Día cerrado. El PDF y el Excel ya están listos.' },
    });
  });

  it('desmarcar um item volta a impedir o fechamento', async () => {
    await abrirTela();
    botao('Todo limpio').click();
    await atualizar();

    caixas()[1].click();
    await atualizar();
    botao('Cerrar el día').click();
    await atualizar();

    http.expectNone({ method: 'POST' });
    expect(tela().querySelector('[role="alert"]')?.textContent).toContain('Faltan: Mesas.');
  });

  it('com sabor em andamento, não mostra a limpeza e diz o que falta', async () => {
    await abrirTela(dia({ sabores: [sabor({ nomeReceita: 'Maracuyá', status: 'EmAndamento' })] }));

    expect(caixas().length).toBe(0);
    expect(tela().querySelector('[role="alert"]')?.textContent).toContain('Maracuyá');
  });

  it('sem dia aberto, volta para a tela de hoje', async () => {
    const navegar = vi
      .spyOn(TestBed.inject(Router), 'navigate')
      .mockReturnValue(Promise.resolve(true));

    await abrirTela(null);

    expect(navegar).toHaveBeenCalledWith(['/']);
  });

  it('a mensagem de erro da API aparece na tela', async () => {
    await abrirTela();
    botao('Todo limpio').click();
    await atualizar();

    botao('Cerrar el día').click();
    http
      .expectOne({ method: 'POST', url: '/api/dias-producao/2026-11-12/fechar' })
      .flush(
        { detail: 'Ainda há sabores sem finalizar: Coco.' },
        { status: 409, statusText: 'Conflict' },
      );
    await atualizar();

    expect(tela().querySelector('[role="alert"]')?.textContent).toContain('Coco');
  });
});
