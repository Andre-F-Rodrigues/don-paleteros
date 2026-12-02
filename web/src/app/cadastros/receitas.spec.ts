import { registerLocaleData } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import localeEs from '@angular/common/locales/es';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { Ingrediente, ReceitaDetalhe, ReceitaResumo } from '../api/modelos';
import { ReceitaDetalheTela } from './receita-detalhe';
import { abrirBusca, escolherNaBusca, opcoesDaBusca } from '../busca/busca.spec-helper';
import { EditorDeReceita } from './receita-editor';
import { ReceitasLista } from './receitas-lista';

registerLocaleData(localeEs);

const ingredientes: Ingrediente[] = [
  { id: 1, nome: 'Agua', unidade: 'Mililitro', exigeLote: false, tipo: 'Receita' },
  { id: 2, nome: 'Azúcar', unidade: 'Grama', exigeLote: true, tipo: 'Receita' },
  { id: 3, nome: 'Dulce de leche', unidade: 'Grama', exigeLote: true, tipo: 'Receita' },
  { id: 9, nome: 'Palito', unidade: 'Unidade', exigeLote: true, tipo: 'MaterialDoDia' },
];

const coco: ReceitaDetalhe = {
  id: 10,
  nome: 'Coco',
  categoria: 'Especiais',
  ativa: true,
  versoes: [
    {
      numero: 1,
      ativa: false,
      rendimentoPorReceita: 30,
      pasteuriza: true,
      criadaEm: '2026-11-01T10:00:00Z',
      motivo: null,
      itens: [
        {
          ingredienteId: 2,
          ingrediente: 'Azúcar',
          unidade: 'Grama',
          etapa: 'Massa',
          quantidade: 200,
        },
      ],
    },
    {
      numero: 2,
      ativa: true,
      rendimentoPorReceita: 42,
      pasteuriza: true,
      criadaEm: '2026-11-10T10:00:00Z',
      motivo: 'Más dulce',
      itens: [
        {
          ingredienteId: 1,
          ingrediente: 'Agua',
          unidade: 'Mililitro',
          etapa: 'Massa',
          quantidade: 2000,
        },
        {
          ingredienteId: 2,
          ingrediente: 'Azúcar',
          unidade: 'Grama',
          etapa: 'Massa',
          quantidade: 350.5,
        },
      ],
    },
  ],
};

describe('Recetas', () => {
  let http: HttpTestingController;
  let idNaRota: string | null = null;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: LOCALE_ID, useValue: 'es-ES' },
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              get paramMap() {
                return convertToParamMap(idNaRota ? { id: idNaRota } : {});
              },
            },
          },
        },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function atualizar<T>(fixture: ComponentFixture<T>): Promise<void> {
    await fixture.whenStable();
    fixture.detectChanges();
  }

  function botao(tela: HTMLElement, texto: string): HTMLButtonElement {
    const encontrado = [...tela.querySelectorAll('button')].find(
      (b) => b.textContent?.trim() === texto,
    );
    if (!encontrado) {
      throw new Error(`Botão "${texto}" não encontrado`);
    }

    return encontrado;
  }

  function escrever(tela: HTMLElement, rotulo: string, valor: string): void {
    const campo = tela.querySelector<HTMLInputElement>(`input[aria-label="${rotulo}"]`);
    if (!campo) {
      throw new Error(`Campo "${rotulo}" não encontrado`);
    }

    campo.value = valor;
    campo.dispatchEvent(new Event('input'));
  }

  function escolher(tela: HTMLElement, rotulo: string, indice: number): void {
    const select = tela.querySelector<HTMLSelectElement>(`select[aria-label="${rotulo}"]`);
    if (!select) {
      throw new Error(`Seleção "${rotulo}" não encontrada`);
    }

    select.selectedIndex = indice;
    select.dispatchEvent(new Event('change'));
  }

  /** O ingrediente de cada linha é um campo de busca; 1 = a primeira opção da lista. */
  function escolherIngrediente(
    fixture: ComponentFixture<EditorDeReceita>,
    rotulo: string,
    indice: number,
  ): void {
    escolherNaBusca(
      fixture.nativeElement as HTMLElement,
      () => fixture.detectChanges(),
      rotulo,
      indice,
    );
  }

  describe('a lista', () => {
    it('pede também as desativadas e as mostra no fim do grupo', async () => {
      const resumos: ReceitaResumo[] = [
        {
          id: 1,
          nome: 'Melón',
          categoria: 'Frutas',
          ativa: false,
          versaoAtiva: 1,
          rendimentoPorReceita: 24,
          pasteuriza: false,
        },
        {
          id: 2,
          nome: 'Fresa',
          categoria: 'Frutas',
          ativa: true,
          versaoAtiva: 3,
          rendimentoPorReceita: 35,
          pasteuriza: false,
        },
      ];
      const fixture = TestBed.createComponent(ReceitasLista);
      fixture.detectChanges();
      const requisicao = http.expectOne((r) => r.url === '/api/receitas');
      expect(requisicao.request.params.get('incluirInativas')).toBe('true');
      requisicao.flush(resumos);
      await atualizar(fixture);

      const linhas = [
        ...fixture.nativeElement.querySelectorAll('[data-testid^="receita-"]'),
      ] as HTMLElement[];
      expect(linhas.map((l) => l.querySelector('strong')?.textContent)).toEqual(['Fresa', 'Melón']);
      expect(linhas[1].textContent).toContain('desactivada');

      // A busca acha também pelo português, e diz quando não acha.
      const busca = fixture.nativeElement.querySelector(
        'input[aria-label="Buscar receta"]',
      ) as HTMLInputElement;
      busca.value = 'morango';
      busca.dispatchEvent(new Event('input'));
      fixture.detectChanges();
      const achadas = [
        ...fixture.nativeElement.querySelectorAll('[data-testid^="receita-"] strong'),
      ] as HTMLElement[];
      expect(achadas.map((s) => s.textContent)).toEqual(['Fresa']);

      busca.value = 'chocolate';
      busca.dispatchEvent(new Event('input'));
      fixture.detectChanges();
      expect(fixture.nativeElement.querySelector('[role="status"]')?.textContent).toContain(
        'Ninguna receta para «chocolate»',
      );
    });
  });

  describe('o detalhe', () => {
    async function abrir(): Promise<ComponentFixture<ReceitaDetalheTela>> {
      idNaRota = '10';
      const fixture = TestBed.createComponent(ReceitaDetalheTela);
      fixture.detectChanges();
      http.expectOne('/api/receitas/10').flush(coco);
      await atualizar(fixture);
      return fixture;
    }

    it('mostra a versão em uso primeiro, e só as antigas têm "Volver a esta versión"', async () => {
      const fixture = await abrir();
      const versoes = [
        ...fixture.nativeElement.querySelectorAll('[data-testid^="versao-"]'),
      ] as HTMLElement[];

      expect(versoes.map((v) => v.getAttribute('data-testid'))).toEqual(['versao-2', 'versao-1']);
      expect(versoes[0].textContent).toContain('en uso');
      expect(versoes[0].textContent).toContain('350,5 g');
      expect(versoes[0].textContent).toContain('Más dulce');
      expect(versoes[0].textContent).not.toContain('Volver a esta versión');
      expect(versoes[1].textContent).toContain('Volver a esta versión');
    });

    it('"Volver a esta versión" reativa a antiga', async () => {
      const fixture = await abrir();

      botao(fixture.nativeElement, 'Volver a esta versión').click();
      http.expectOne({ method: 'POST', url: '/api/receitas/10/versoes/1/reativar' }).flush({
        ...coco,
        versoes: coco.versoes.map((v) => ({ ...v, ativa: v.numero === 1 })),
      });
      await atualizar(fixture);

      expect(fixture.nativeElement.querySelector('[data-testid="versao-1"]').textContent).toContain(
        'en uso',
      );
    });

    it('"Desactivar sabor" pede confirmação', async () => {
      const fixture = await abrir();
      const tela = fixture.nativeElement as HTMLElement;

      botao(tela, 'Desactivar sabor').click();
      fixture.detectChanges();
      http.expectNone({ method: 'POST' });
      expect(tela.textContent).toContain('Dejará de aparecer en la producción');

      botao(tela, 'Sí, desactivar').click();
      http
        .expectOne({ method: 'POST', url: '/api/receitas/10/desativar' })
        .flush({ ...coco, ativa: false });
      await atualizar(fixture);

      expect(botao(tela, 'Reactivar sabor')).toBeTruthy();
    });
  });

  describe('o editor', () => {
    it('cria uma receita com vírgula na quantidade, só com ingredientes de receita na lista', async () => {
      idNaRota = null;
      const navegar = vi
        .spyOn(TestBed.inject(Router), 'navigate')
        .mockReturnValue(Promise.resolve(true));
      const fixture = TestBed.createComponent(EditorDeReceita);
      fixture.detectChanges();
      http.expectOne('/api/ingredientes').flush(ingredientes);
      await atualizar(fixture);
      const tela = fixture.nativeElement as HTMLElement;

      abrirBusca(tela, () => fixture.detectChanges(), 'Ingrediente 1');
      expect(opcoesDaBusca(tela, 'Ingrediente 1')).not.toContain('Palito');

      escrever(tela, 'Nombre del sabor', ' Coco ');
      escolher(tela, 'Categoría', 2);
      escrever(tela, 'Paletas por receta', '30');
      escolherIngrediente(fixture, 'Ingrediente 1', 2);
      escrever(tela, 'Cantidad 1', '300,5');
      botao(tela, 'Añadir ingrediente').click();
      fixture.detectChanges();
      escolherIngrediente(fixture, 'Ingrediente 2', 3);
      escrever(tela, 'Cantidad 2', '1000');
      escolher(tela, 'Etapa 2', 1);
      fixture.detectChanges();
      expect(tela.querySelector('[data-testid="item-0"]')?.textContent).toContain('g');

      tela.querySelector('form')?.dispatchEvent(new Event('submit'));
      const requisicao = http.expectOne({ method: 'POST', url: '/api/receitas' });
      expect(requisicao.request.body).toEqual({
        nome: 'Coco',
        categoria: 'Especiais',
        rendimentoPorReceita: 30,
        pasteuriza: false,
        itens: [
          { ingredienteId: 2, quantidade: 300.5, etapa: 'Massa' },
          { ingredienteId: 3, quantidade: 1000, etapa: 'Recheio' },
        ],
      });
      requisicao.flush({ ...coco, id: 11 });
      await atualizar(fixture);

      expect(navegar).toHaveBeenCalledWith(['/gestion/recetas', 11]);
    });

    it('recusa o mesmo ingrediente duas vezes na mesma etapa, sem chamar a API', async () => {
      idNaRota = null;
      const fixture = TestBed.createComponent(EditorDeReceita);
      fixture.detectChanges();
      http.expectOne('/api/ingredientes').flush(ingredientes);
      await atualizar(fixture);
      const tela = fixture.nativeElement as HTMLElement;

      escrever(tela, 'Nombre del sabor', 'Doble');
      escrever(tela, 'Paletas por receta', '10');
      escolherIngrediente(fixture, 'Ingrediente 1', 2);
      escrever(tela, 'Cantidad 1', '100');
      botao(tela, 'Añadir ingrediente').click();
      fixture.detectChanges();
      escolherIngrediente(fixture, 'Ingrediente 2', 2);
      escrever(tela, 'Cantidad 2', '50');

      tela.querySelector('form')?.dispatchEvent(new Event('submit'));
      fixture.detectChanges();

      http.expectNone({ method: 'POST' });
      expect(tela.querySelector('[role="alert"]')?.textContent).toContain(
        'dos veces en la misma etapa',
      );
    });

    it('a versão nova vem com a versão em uso e manda o motivo', async () => {
      idNaRota = '10';
      const navegar = vi
        .spyOn(TestBed.inject(Router), 'navigate')
        .mockReturnValue(Promise.resolve(true));
      const fixture = TestBed.createComponent(EditorDeReceita);
      fixture.detectChanges();
      http.expectOne('/api/ingredientes').flush(ingredientes);
      http.expectOne('/api/receitas/10').flush(coco);
      await atualizar(fixture);
      const tela = fixture.nativeElement as HTMLElement;

      expect(tela.querySelector('h1')?.textContent).toContain('Nueva versión de Coco');
      expect(tela.querySelector('input[aria-label="Nombre del sabor"]')).toBeNull();
      expect(
        tela.querySelector<HTMLInputElement>('input[aria-label="Paletas por receta"]')?.value,
      ).toBe('42');
      expect(tela.querySelector<HTMLInputElement>('input[aria-label="Cantidad 2"]')?.value).toBe(
        '350,5',
      );

      escrever(tela, 'Cantidad 2', '400');
      escrever(tela, 'Motivo del cambio', 'Receta 2027');
      tela.querySelector('form')?.dispatchEvent(new Event('submit'));
      const requisicao = http.expectOne({ method: 'POST', url: '/api/receitas/10/versoes' });
      expect(requisicao.request.body).toEqual({
        rendimentoPorReceita: 42,
        pasteuriza: true,
        itens: [
          { ingredienteId: 1, quantidade: 2000, etapa: 'Massa' },
          { ingredienteId: 2, quantidade: 400, etapa: 'Massa' },
        ],
        motivo: 'Receta 2027',
      });
      requisicao.flush(coco);
      await atualizar(fixture);

      expect(navegar).toHaveBeenCalledWith(['/gestion/recetas', 10]);
    });
  });
});
