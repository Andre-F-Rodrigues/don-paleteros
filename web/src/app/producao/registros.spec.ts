import { registerLocaleData } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import localeEs from '@angular/common/locales/es';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DiaResumo } from '../api/modelos';
import { dia } from './exemplos.spec-helper';
import { Registros } from './registros';

registerLocaleData(localeEs);

const dias: DiaResumo[] = [
  { id: 2, data: '2026-11-12', codigoLote: 'L316', status: 'Aberto', sabores: 1 },
  { id: 1, data: '2026-09-04', codigoLote: 'L247', status: 'Fechado', sabores: 7 },
];

describe('Registros', () => {
  let fixture: ComponentFixture<Registros>;
  let http: HttpTestingController;

  const tela = (): HTMLElement => fixture.nativeElement as HTMLElement;

  async function atualizar(): Promise<void> {
    await fixture.whenStable();
    fixture.detectChanges();
  }

  async function abrirTela(): Promise<void> {
    fixture = TestBed.createComponent(Registros);
    fixture.detectChanges();
    http.expectOne('/api/dias-producao').flush(dias);
    await atualizar();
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

  function buscar(): void {
    tela().querySelector<HTMLFormElement>('form')?.dispatchEvent(new Event('submit'));
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [Registros],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'es-ES' }],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lista todos os dias, cada um com o PDF e o Excel', async () => {
    await abrirTela();

    const lote247 = tela().querySelector('[data-testid="dia-2026-09-04"]');
    expect(lote247?.textContent).toContain('L247');
    expect(lote247?.textContent).toContain('7 sabores');
    expect(lote247?.querySelector('a[href="/api/dias-producao/2026-09-04/relatorio.pdf"]')).not.toBeNull();
    expect(lote247?.querySelector('a[href="/api/dias-producao/2026-09-04/relatorio.xlsx"]')).not.toBeNull();
  });

  it('busca pelo lote', async () => {
    await abrirTela();

    escrever('Lote', ' L247 ');
    buscar();
    const requisicao = http.expectOne((r) => r.url === '/api/dias-producao' && r.params.get('lote') === 'L247');
    requisicao.flush([dias[1]]);
    await atualizar();

    expect(tela().querySelectorAll('[data-testid^="dia-"]').length).toBe(1);
  });

  it('busca pela data, e uma data sem produção não é erro', async () => {
    await abrirTela();

    escrever('Fecha', '2026-09-05');
    buscar();
    http.expectOne('/api/dias-producao/2026-09-05').flush({ detail: 'Não há dia.' }, { status: 404, statusText: 'Not Found' });
    await atualizar();

    expect(tela().querySelector('[role="alert"]')).toBeNull();
    expect(tela().textContent).toContain('No se encontró ningún día de producción.');

    escrever('Fecha', '2026-11-12');
    buscar();
    http.expectOne('/api/dias-producao/2026-11-12').flush(dia());
    await atualizar();
    expect(tela().querySelector('[data-testid="dia-2026-11-12"]')?.textContent).toContain('L316');
  });

  it('o Excel do período só aparece com as duas datas na ordem certa', async () => {
    await abrirTela();
    expect(tela().querySelector('[data-testid="periodo-invalido"]')).not.toBeNull();

    escrever('Desde', '2026-11-01');
    escrever('Hasta', '2026-09-01');
    expect(tela().querySelector('[data-testid="periodo"]')).toBeNull();

    escrever('Hasta', '2026-11-30');
    expect(tela().querySelector('[data-testid="periodo"]')?.getAttribute('href')).toBe(
      '/api/relatorios/produccion.xlsx?desde=2026-11-01&hasta=2026-11-30',
    );
  });
});
