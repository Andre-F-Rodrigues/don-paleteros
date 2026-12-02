import { registerLocaleData } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import localeEs from '@angular/common/locales/es';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { Preparo, ReceitaResumo } from '../api/modelos';
import { dia, sabor } from './exemplos.spec-helper';
import { NovoSabor } from './novo-sabor';

registerLocaleData(localeEs);

const receitas: ReceitaResumo[] = [
  {
    id: 10,
    nome: 'Coco',
    categoria: 'Especiais',
    ativa: true,
    versaoAtiva: 1,
    rendimentoPorReceita: 30,
    pasteuriza: true,
  },
  {
    id: 11,
    nome: 'Fresa',
    categoria: 'Frutas',
    ativa: true,
    versaoAtiva: 2,
    rendimentoPorReceita: 35,
    pasteuriza: false,
  },
];

function preparo(quantidade: number, leiteSemLotes = false): Preparo {
  return {
    receitaId: 10,
    receita: 'Coco',
    versao: 1,
    pasteuriza: true,
    quantidadeDeReceitas: quantidade,
    rendimentoPrevisto: 30 * quantidade,
    itens: [
      {
        ingredienteId: 1,
        ingrediente: 'Agua',
        unidade: 'Mililitro',
        etapa: 'Massa',
        quantidade: 2000 * quantidade,
      },
      {
        ingredienteId: 2,
        ingrediente: 'Leche en polvo',
        unidade: 'Grama',
        etapa: 'Massa',
        quantidade: 250 * quantidade,
      },
      {
        ingredienteId: 3,
        ingrediente: 'Dulce de leche',
        unidade: 'Grama',
        etapa: 'Recheio',
        quantidade: 800 * quantidade,
      },
    ],
    lotes: [
      {
        ingredienteId: 1,
        ingrediente: 'Agua',
        exigeLote: false,
        loteSugeridoId: null,
        disponiveis: [],
      },
      {
        ingredienteId: 2,
        ingrediente: 'Leche en polvo',
        exigeLote: true,
        loteSugeridoId: leiteSemLotes ? null : 7,
        disponiveis: leiteSemLotes
          ? []
          : [
              {
                id: 7,
                codigo: '380797',
                validadeTexto: '02/06/2027',
                dataEntrada: '2026-10-13',
                produto: 'Leche 26%',
                fornecedor: 'Lácteos Norte',
              },
              {
                id: 8,
                codigo: '390001',
                validadeTexto: '01/2028',
                dataEntrada: '2026-11-01',
                produto: 'Leche 26%',
                fornecedor: 'Lácteos Norte',
              },
            ],
      },
      {
        ingredienteId: 3,
        ingrediente: 'Dulce de leche',
        exigeLote: true,
        loteSugeridoId: 9,
        disponiveis: [
          {
            id: 9,
            codigo: 'CB-1',
            validadeTexto: '03/2027',
            dataEntrada: '2026-10-01',
            produto: 'Dulce de leche',
            fornecedor: 'Casa Baltar',
          },
        ],
      },
    ],
  };
}

describe('NovoSabor', () => {
  let fixture: ComponentFixture<NovoSabor>;
  let http: HttpTestingController;

  const tela = (): HTMLElement => fixture.nativeElement as HTMLElement;

  async function atualizar(): Promise<void> {
    await fixture.whenStable();
    fixture.detectChanges();
  }

  async function abrirTela(): Promise<void> {
    fixture = TestBed.createComponent(NovoSabor);
    fixture.detectChanges();
    http.expectOne('/api/producao/hoje').flush({ data: '2026-11-12', dia: dia() });
    http.expectOne('/api/receitas').flush(receitas);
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

  async function escolherCoco(leiteSemLotes = false): Promise<void> {
    botao('Coco').click();
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/receitas/10/preparo').flush(preparo(1, leiteSemLotes));
    await atualizar();
  }

  function radiosDe(ingredienteId: number): HTMLInputElement[] {
    return [
      ...tela().querySelectorAll<HTMLInputElement>(
        `[data-testid="lotes-${ingredienteId}"] input[type="radio"]`,
      ),
    ];
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [NovoSabor],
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

  it('agrupa os sabores ativos por categoria, em espanhol', async () => {
    await abrirTela();

    const titulos = [...tela().querySelectorAll('h2')].map((h) => h.textContent?.trim());
    expect(titulos).toEqual(['Frutas', 'Especiales']);
  });

  it('a busca filtra os sabores, também pelo português, e diz quando não acha', async () => {
    await abrirTela();
    const busca = tela().querySelector<HTMLInputElement>('input[aria-label="Buscar sabor"]')!;

    busca.value = 'morango';
    busca.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(
      [...tela().querySelectorAll('button.receita')].map((b) => b.textContent?.trim()),
    ).toEqual(['Fresa']);
    expect([...tela().querySelectorAll('h2')].map((h) => h.textContent?.trim())).toEqual([
      'Frutas',
    ]);

    busca.value = 'chocolate';
    busca.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(tela().querySelectorAll('button.receita').length).toBe(0);
    expect(tela().querySelector('[role="status"]')?.textContent).toContain(
      'Ningún sabor para «chocolate»',
    );
  });

  it('mostra o que pesar com a data do dia e o lote que vence antes já marcado', async () => {
    await abrirTela();
    await escolherCoco();

    expect(tela().textContent).toContain('2.000 ml');
    expect(tela().textContent).toContain('(relleno)');
    expect(radiosDe(2)[0].checked).toBe(true);
    expect(radiosDe(2)[1].checked).toBe(false);
    expect(botao('Empezar').disabled).toBe(false);
  });

  it('pede o preparo de novo ao mudar a quantidade, mantendo o lote escolhido', async () => {
    await abrirTela();
    await escolherCoco();
    radiosDe(2)[1].click();
    await atualizar();

    tela().querySelector<HTMLButtonElement>('button[aria-label="Una receta más"]')?.click();
    fixture.detectChanges();
    const requisicao = http.expectOne((r) => r.url === '/api/receitas/10/preparo');
    expect(requisicao.request.params.get('receitas')).toBe('2');
    expect(requisicao.request.params.get('data')).toBe('2026-11-12');
    requisicao.flush(preparo(2));
    await atualizar();

    expect(tela().querySelector('[data-testid="previsto"]')?.textContent).toBe('60');
    expect(radiosDe(2)[1].checked).toBe(true);
  });

  it('"Sin lote" só aparece para o ingrediente que não exige lote', async () => {
    await abrirTela();
    await escolherCoco();

    expect(tela().querySelector('[data-testid="lotes-1"]')?.textContent).toContain('Sin lote');
    expect(tela().querySelector('[data-testid="lotes-2"]')?.textContent).not.toContain('Sin lote');
  });

  it('sem lote cadastrado de um ingrediente que exige, avisa e não deixa começar', async () => {
    await abrirTela();
    await escolherCoco(true);

    expect(tela().querySelector('[data-testid="lotes-2"]')?.textContent).toContain(
      'No hay lotes de Leche en polvo',
    );
    expect(botao('Empezar').disabled).toBe(true);
  });

  it('"Empezar" envia só os lotes escolhidos e abre a leva nova', async () => {
    const navegar = vi
      .spyOn(TestBed.inject(Router), 'navigate')
      .mockReturnValue(Promise.resolve(true));
    await abrirTela();
    await escolherCoco();

    botao('Empezar').click();
    const requisicao = http.expectOne({
      method: 'POST',
      url: '/api/dias-producao/2026-11-12/sabores',
    });
    expect(requisicao.request.body).toEqual({
      receitaId: 10,
      quantidadeDeReceitas: 1,
      lotes: [
        { ingredienteId: 2, loteId: 7 },
        { ingredienteId: 3, loteId: 9 },
      ],
    });
    requisicao.flush(dia({ sabores: [sabor({ numero: 1 }), sabor({ numero: 2 })] }));
    await atualizar();

    expect(navegar).toHaveBeenCalledWith(['/sabores', 2]);
  });
});
