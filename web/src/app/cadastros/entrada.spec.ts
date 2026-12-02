import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Fornecedor, Ingrediente, LoteDisponivel, Produto } from '../api/modelos';
import { escolherNaBusca, opcoesDaBusca, textoDaBusca } from '../busca/busca.spec-helper';
import { Entrada } from './entrada';

const fornecedores: Fornecedor[] = [
  { id: 1, nome: 'Frutas Levante' },
  { id: 2, nome: 'Lácteos Norte' },
];

const ingredientes: Ingrediente[] = [
  { id: 10, nome: 'Pasta de pistacho', unidade: 'Grama', exigeLote: true, tipo: 'Receita' },
  { id: 11, nome: 'Leche en polvo', unidade: 'Grama', exigeLote: true, tipo: 'Receita' },
];

const produtos: Produto[] = [
  { id: 100, fornecedorId: 1, ingredienteId: 10, descricao: 'Bote 1kg Pasta 100% Pistacho' },
  { id: 101, fornecedorId: 2, ingredienteId: 11, descricao: 'Leche en polvo 26%' },
];

const lotes: LoteDisponivel[] = [
  {
    id: 7,
    codigo: 'L25C003P1',
    validadeTexto: '12/2026',
    dataEntrada: '2026-09-10',
    produto: 'Bote 1kg',
    fornecedor: 'Frutas Levante',
  },
];

describe('Entrada', () => {
  let fixture: ComponentFixture<Entrada>;
  let http: HttpTestingController;

  const tela = (): HTMLElement => fixture.nativeElement as HTMLElement;

  async function atualizar(): Promise<void> {
    await fixture.whenStable();
    fixture.detectChanges();
  }

  async function abrirTela(): Promise<void> {
    fixture = TestBed.createComponent(Entrada);
    fixture.detectChanges();
    http.expectOne('/api/fornecedores').flush(fornecedores);
    http.expectOne('/api/produtos').flush(produtos);
    http.expectOne('/api/ingredientes').flush(ingredientes);
    http.expectOne('/api/producao/hoje').flush({ data: '2026-11-13', dia: null });
    await atualizar();
  }

  /** Lista comum (select) ou campo de busca: o índice conta como no select, com 1 = a primeira opção. */
  function escolher(rotulo: string, indice: number): void {
    const select = tela().querySelector<HTMLSelectElement>(`select[aria-label="${rotulo}"]`);
    if (!select) {
      escolherNaBusca(tela(), () => fixture.detectChanges(), rotulo, indice);
      return;
    }

    select.selectedIndex = indice;
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();
  }

  function escrever(rotulo: string, valor: string): void {
    const campo = tela().querySelector<HTMLInputElement>(`input[aria-label="${rotulo}"]`);
    if (!campo) {
      throw new Error(`Campo "${rotulo}" não encontrado`);
    }

    campo.value = valor;
    campo.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  function clicar(texto: string): void {
    const botao = [...tela().querySelectorAll('button')].find(
      (b) => b.textContent?.trim() === texto,
    );
    if (!botao) {
      throw new Error(`Botão "${texto}" não encontrado`);
    }

    botao.click();
    fixture.detectChanges();
  }

  function enviar(): void {
    tela().querySelector<HTMLFormElement>('form')?.dispatchEvent(new Event('submit'));
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [Entrada],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('mostra só os produtos do fornecedor escolhido', async () => {
    await abrirTela();

    escolher('Proveedor', 1);
    escolherNaBusca(tela(), () => fixture.detectChanges(), 'Producto', 1);
    tela()
      .querySelector<HTMLInputElement>('input[aria-label="Producto"]')
      ?.dispatchEvent(new Event('focus'));
    fixture.detectChanges();

    expect(opcoesDaBusca(tela(), 'Producto')).toEqual([
      'Bote 1kg Pasta 100% Pistacho (Pasta de pistacho)',
    ]);
  });

  function tocar(rotulo: string): void {
    const alvo =
      tela().querySelector<HTMLButtonElement>(`button[aria-label="${rotulo}"]`) ??
      [...tela().querySelectorAll('button')].find((b) => b.textContent?.trim() === rotulo);
    if (!alvo) {
      throw new Error(`Botão "${rotulo}" não encontrado`);
    }

    alvo.click();
    fixture.detectChanges();
  }

  it('com "solo mes y año", o mês é um botão, o ano começa no de hoje e anda com − / +', async () => {
    await abrirTela();
    escolher('Proveedor', 1);
    escolher('Producto', 1);
    escrever('Lote', ' L25C003P1 ');
    tocar('Solo mes y año');
    tocar('diciembre');
    expect(tela().querySelector('[data-testid="ano"]')?.textContent?.trim()).toBe('2026');
    tocar('Un año más');
    tocar('Un año menos');
    tocar('Un año más');

    expect(
      tela().querySelector('button[aria-label="diciembre"]')?.getAttribute('aria-pressed'),
    ).toBe('true');
    enviar();
    const requisicao = http.expectOne({ method: 'POST', url: '/api/lotes-materia-prima' });
    expect(requisicao.request.body).toEqual({
      produtoId: 100,
      codigo: 'L25C003P1',
      validade: { ano: 2027, mes: 12, dia: null },
      dataEntrada: '2026-11-13',
    });
    requisicao.flush({
      id: 7,
      produtoId: 100,
      codigo: 'L25C003P1',
      validadeTexto: '12/2026',
      dataEntrada: '2026-11-13',
      esgotadoEm: null,
    });
    await atualizar();

    expect(tela().querySelector('[role="status"]')?.textContent).toContain(
      'Lote L25C003P1 registrado (cad. 12/2026).',
    );
  });

  it('depois de registrar, limpa o item mas mantém o fornecedor e a data, para o próximo da mesma nota', async () => {
    await abrirTela();
    escolher('Proveedor', 2);
    escolher('Producto', 1);
    escrever('Lote', '380797');
    escrever('Fecha de caducidad', '2027-06-02');

    enviar();
    const requisicao = http.expectOne({ method: 'POST', url: '/api/lotes-materia-prima' });
    expect(requisicao.request.body.validade).toEqual({ ano: 2027, mes: 6, dia: 2 });
    requisicao.flush({
      id: 8,
      produtoId: 101,
      codigo: '380797',
      validadeTexto: '02/06/2027',
      dataEntrada: '2026-11-13',
      esgotadoEm: null,
    });
    await atualizar();

    expect(textoDaBusca(tela(), 'Proveedor')).toBe('Lácteos Norte');
    expect(textoDaBusca(tela(), 'Producto')).toBe('');
    expect(tela().querySelector<HTMLInputElement>('input[aria-label="Lote"]')?.value).toBe('');
    expect(
      tela().querySelector<HTMLInputElement>('input[aria-label="Fecha de entrada"]')?.value,
    ).toBe('2026-11-13');
  });

  it('sem produto ou sem caducidad, avisa e não envia', async () => {
    await abrirTela();

    enviar();
    expect(tela().querySelector('[role="alert"]')?.textContent).toContain('Elija el producto.');

    escolher('Proveedor', 1);
    escolher('Producto', 1);
    escrever('Lote', 'X');
    enviar();
    expect(tela().querySelector('[role="alert"]')?.textContent).toContain('Escriba la caducidad.');

    http.expectNone({ method: 'POST' });
  });

  it('"Se acabó" pede confirmação antes de marcar o lote', async () => {
    await abrirTela();
    escolher('Ingrediente del lote que se acabó', 1);
    http.expectOne('/api/ingredientes/10/lotes-disponiveis').flush(lotes);
    await atualizar();

    clicar('Se acabó');
    http.expectNone({ method: 'POST' });
    expect(tela().textContent).toContain('¿Seguro? No se puede deshacer.');

    clicar('Sí, se acabó');
    http.expectOne({ method: 'POST', url: '/api/lotes-materia-prima/7/esgotar' }).flush({});
    http.expectOne('/api/ingredientes/10/lotes-disponiveis').flush([]);
    await atualizar();

    expect(tela().textContent).toContain('No hay lotes de este ingrediente.');
  });

  it('"Cancelar" desiste do "Se acabó"', async () => {
    await abrirTela();
    escolher('Ingrediente del lote que se acabó', 1);
    http.expectOne('/api/ingredientes/10/lotes-disponiveis').flush(lotes);
    await atualizar();

    clicar('Se acabó');
    clicar('Cancelar');

    http.expectNone({ method: 'POST' });
    expect(tela().textContent).not.toContain('¿Seguro?');
  });
});
