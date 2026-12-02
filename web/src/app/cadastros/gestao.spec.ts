import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, UrlTree, provideRouter } from '@angular/router';
import { Ingrediente } from '../api/modelos';
import { escolherNaBusca } from '../busca/busca.spec-helper';
import { Casca } from '../casca/casca';
import { adminGuard } from '../sessao/admin.guard';
import { SessaoService } from '../sessao/sessao.service';
import { Fornecedores } from './fornecedores';
import { Ingredientes } from './ingredientes';

const agua: Ingrediente = {
  id: 1,
  nome: 'Agua',
  unidade: 'Mililitro',
  exigeLote: true,
  tipo: 'Receita',
};
const palito: Ingrediente = {
  id: 2,
  nome: 'Palito',
  unidade: 'Unidade',
  exigeLote: true,
  tipo: 'MaterialDoDia',
};

describe('Gestión', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function atualizar<T>(fixture: ComponentFixture<T>): Promise<void> {
    await fixture.whenStable();
    fixture.detectChanges();
  }

  describe('o menu e o guard', () => {
    it('o menu "Gestión" aparece para o admin e some para a produção', () => {
      const sessao = TestBed.inject(SessaoService);

      sessao.usuario.set({ email: 'marta@example.com', nome: 'Rosa', perfis: ['Admin'] });
      const comoAdmin = TestBed.createComponent(Casca);
      comoAdmin.detectChanges();
      expect(comoAdmin.nativeElement.querySelector('[data-testid="menu-gestion"]')).not.toBeNull();

      sessao.usuario.set({ email: 'mae@example.com', nome: 'Rosa', perfis: ['Producao'] });
      comoAdmin.detectChanges();
      expect(comoAdmin.nativeElement.querySelector('[data-testid="menu-gestion"]')).toBeNull();
      expect(comoAdmin.nativeElement.querySelector('a[href="/entrada"]')).not.toBeNull();
    });

    it('o guard manda quem não é admin de volta para a produção de hoje', () => {
      TestBed.inject(SessaoService).usuario.set({
        email: 'mae@example.com',
        nome: 'Rosa',
        perfis: ['Producao'],
      });

      const resultado = TestBed.runInInjectionContext(() => adminGuard({} as never, {} as never));

      expect(resultado).toBeInstanceOf(UrlTree);
      expect(TestBed.inject(Router).serializeUrl(resultado as UrlTree)).toBe('/');
    });

    it('o guard deixa o admin passar', () => {
      TestBed.inject(SessaoService).usuario.set({
        email: 'marta@example.com',
        nome: 'Rosa',
        perfis: ['Admin'],
      });

      expect(TestBed.runInInjectionContext(() => adminGuard({} as never, {} as never))).toBe(true);
    });
  });

  describe('Ingredientes', () => {
    it('mostra unidade e tipo em espanhol, e o interruptor chama o PUT do "exige lote"', async () => {
      const fixture = TestBed.createComponent(Ingredientes);
      fixture.detectChanges();
      http.expectOne('/api/ingredientes').flush([agua, palito]);
      await atualizar(fixture);

      const linhaDaAgua = fixture.nativeElement.querySelector(
        '[data-testid="ingrediente-1"]',
      ) as HTMLElement;
      expect(linhaDaAgua.textContent).toContain('Mililitros · Ingrediente de receta');
      expect(
        fixture.nativeElement.querySelector('[data-testid="ingrediente-2"]').textContent,
      ).toContain('Material del día');

      linhaDaAgua.querySelector<HTMLButtonElement>('button[role="switch"]')?.click();
      const requisicao = http.expectOne({ method: 'PUT', url: '/api/ingredientes/1/exige-lote' });
      expect(requisicao.request.body).toEqual({ exigeLote: false });
      requisicao.flush({ ...agua, exigeLote: false });
      await atualizar(fixture);
    });

    it('cria um material do dia sem lote obrigatório', async () => {
      const fixture = TestBed.createComponent(Ingredientes);
      fixture.detectChanges();
      http.expectOne('/api/ingredientes').flush([]);
      await atualizar(fixture);
      const tela = fixture.nativeElement as HTMLElement;

      const nome = tela.querySelector<HTMLInputElement>(
        'input[aria-label="Nombre del ingrediente"]',
      )!;
      nome.value = 'Embalaje';
      nome.dispatchEvent(new Event('input'));
      const unidade = tela.querySelector<HTMLSelectElement>('select[aria-label="Unidad"]')!;
      unidade.selectedIndex = 2;
      unidade.dispatchEvent(new Event('change'));
      const tipo = tela.querySelector<HTMLSelectElement>('select[aria-label="Tipo"]')!;
      tipo.selectedIndex = 1;
      tipo.dispatchEvent(new Event('change'));
      tela.querySelector<HTMLInputElement>('input[type="checkbox"]')?.click();
      fixture.detectChanges();

      tela.querySelector('form')?.dispatchEvent(new Event('submit'));
      const requisicao = http.expectOne({ method: 'POST', url: '/api/ingredientes' });
      expect(requisicao.request.body).toEqual({
        nome: 'Embalaje',
        unidade: 'Unidade',
        exigeLote: false,
        tipo: 'MaterialDoDia',
      });
      requisicao.flush(palito);
      http.expectOne('/api/ingredientes').flush([palito]);
      await atualizar(fixture);
    });
  });

  describe('Proveedores y productos', () => {
    async function abrir(): Promise<ComponentFixture<Fornecedores>> {
      const fixture = TestBed.createComponent(Fornecedores);
      fixture.detectChanges();
      http.expectOne('/api/fornecedores').flush([{ id: 5, nome: 'Bases Italia' }]);
      http
        .expectOne('/api/ingredientes')
        .flush([
          { id: 3, nome: 'Base de fruta', unidade: 'Grama', exigeLote: true, tipo: 'Receita' },
        ]);
      http
        .expectOne('/api/produtos')
        .flush([{ id: 9, fornecedorId: 5, ingredienteId: 3, descricao: 'Base Frutta Natura' }]);
      await atualizar(fixture);
      return fixture;
    }

    it('lista os produtos de cada fornecedor com o ingrediente da receita', async () => {
      const fixture = await abrir();

      expect(
        fixture.nativeElement.querySelector('[data-testid="fornecedor-5"]').textContent,
      ).toContain('Base Frutta Natura → Base de fruta');
    });

    it('produto sem fornecedor ou ingrediente avisa e não envia', async () => {
      const fixture = await abrir();
      const formularios = fixture.nativeElement.querySelectorAll(
        'form',
      ) as NodeListOf<HTMLFormElement>;

      formularios[1].dispatchEvent(new Event('submit'));
      fixture.detectChanges();

      http.expectNone({ method: 'POST' });
      expect(fixture.nativeElement.textContent).toContain('Elija el proveedor y el ingrediente.');
    });

    it('cria o produto ligando o nome da nota ao ingrediente', async () => {
      const fixture = await abrir();
      const tela = fixture.nativeElement as HTMLElement;
      escolherNaBusca(tela, () => fixture.detectChanges(), 'Proveedor del producto', 1);
      escolherNaBusca(tela, () => fixture.detectChanges(), 'Ingrediente del producto', 1);
      const descricao = tela.querySelector<HTMLInputElement>(
        'input[aria-label="Descripción del producto"]',
      )!;
      descricao.value = 'Base Universale B-Free';
      descricao.dispatchEvent(new Event('input'));

      (tela.querySelectorAll('form')[1] as HTMLFormElement).dispatchEvent(new Event('submit'));
      const requisicao = http.expectOne({ method: 'POST', url: '/api/produtos' });
      expect(requisicao.request.body).toEqual({
        fornecedorId: 5,
        ingredienteId: 3,
        descricao: 'Base Universale B-Free',
      });
      requisicao.flush({
        id: 10,
        fornecedorId: 5,
        ingredienteId: 3,
        descricao: 'Base Universale B-Free',
      });
      http.expectOne('/api/fornecedores').flush([]);
      http.expectOne('/api/ingredientes').flush([]);
      http.expectOne('/api/produtos').flush([]);
      await atualizar(fixture);
    });
  });
});
