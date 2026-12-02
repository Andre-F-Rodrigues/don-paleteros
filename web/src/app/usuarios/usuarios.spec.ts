import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Usuario } from '../api/modelos';
import { Casca } from '../casca/casca';
import { Gestao } from '../gestao/gestao';
import { SessaoService } from '../sessao/sessao.service';
import { TrocarSenha } from './trocar-senha';
import { Usuarios } from './usuarios';

const marta: Usuario = {
  id: 1,
  nome: 'Marta',
  email: 'marta@example.com',
  perfil: 'Admin',
  ativo: true,
};
const rosa: Usuario = {
  id: 2,
  nome: 'Rosa',
  email: 'rosa@example.com',
  perfil: 'Producao',
  ativo: true,
};
const antigo: Usuario = {
  id: 3,
  nome: 'Pepe',
  email: 'pepe@example.com',
  perfil: 'Producao',
  ativo: false,
};

describe('Usuarios', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(SessaoService).usuario.set({
      email: 'marta@example.com',
      nome: 'Marta',
      perfis: ['Admin'],
    });
  });

  afterEach(() => http.verify());

  async function atualizar<T>(fixture: ComponentFixture<T>): Promise<void> {
    await fixture.whenStable();
    fixture.detectChanges();
  }

  function botao(raiz: HTMLElement, texto: string): HTMLButtonElement {
    const encontrado = [...raiz.querySelectorAll('button')].find(
      (b) => b.textContent?.trim() === texto,
    );
    if (!encontrado) {
      throw new Error(`Botão "${texto}" não encontrado`);
    }

    return encontrado;
  }

  function escrever(tela: HTMLElement, rotulo: string, valor: string): void {
    const campo = tela.querySelector<HTMLInputElement | HTMLSelectElement>(
      `[aria-label="${rotulo}"]`,
    );
    if (!campo) {
      throw new Error(`Campo "${rotulo}" não encontrado`);
    }

    campo.value = valor;
    campo.dispatchEvent(new Event(campo instanceof HTMLSelectElement ? 'change' : 'input'));
  }

  async function abrir(
    usuarios: Usuario[] = [marta, rosa, antigo],
  ): Promise<ComponentFixture<Usuarios>> {
    const fixture = TestBed.createComponent(Usuarios);
    fixture.detectChanges();
    http.expectOne('/api/usuarios').flush(usuarios);
    await atualizar(fixture);
    return fixture;
  }

  function linha(fixture: ComponentFixture<unknown>, id: number): HTMLElement {
    return fixture.nativeElement.querySelector(`[data-testid="usuario-${id}"]`) as HTMLElement;
  }

  it('lista com o perfil em espanhol, marca a própria linha e o desativado', async () => {
    const fixture = await abrir();

    expect(linha(fixture, 1).textContent).toContain('Marta (usted)');
    expect(linha(fixture, 1).textContent).toContain('marta@example.com · Administrador');
    expect(linha(fixture, 2).textContent).toContain('Producción');
    expect(linha(fixture, 2).textContent).not.toContain('(usted)');
    expect(linha(fixture, 3).textContent).toContain('desactivado');
    expect(botao(linha(fixture, 3), 'Reactivar')).toBeTruthy();
    expect(linha(fixture, 3).textContent).not.toContain('Nueva contraseña');
  });

  it('cria o usuário com o perfil escolhido e recarrega a lista', async () => {
    const fixture = await abrir();
    const tela = fixture.nativeElement as HTMLElement;

    escrever(tela, 'Nombre', 'Lucía');
    escrever(tela, 'Correo', 'lucia@example.com');
    escrever(tela, 'Perfil', 'Admin');
    escrever(tela, 'Contraseña inicial', 'una frase bien larga');
    botao(tela, 'Crear usuario').click();

    const requisicao = http.expectOne({ method: 'POST', url: '/api/usuarios' });
    expect(requisicao.request.body).toEqual({
      nome: 'Lucía',
      email: 'lucia@example.com',
      perfil: 'Admin',
      senha: 'una frase bien larga',
    });
    requisicao.flush({
      id: 4,
      nome: 'Lucía',
      email: 'lucia@example.com',
      perfil: 'Admin',
      ativo: true,
    });
    http.expectOne('/api/usuarios').flush([marta, rosa, antigo]);
    await atualizar(fixture);

    expect(tela.querySelector<HTMLInputElement>('[aria-label="Nombre"]')?.value).toBe('');
  });

  it('mostra o erro da API ao criar', async () => {
    const fixture = await abrir();
    const tela = fixture.nativeElement as HTMLElement;

    botao(tela, 'Crear usuario').click();
    http
      .expectOne({ method: 'POST', url: '/api/usuarios' })
      .flush(
        { detail: 'Ya existe un usuario con ese correo.' },
        { status: 409, statusText: 'Conflict' },
      );
    await atualizar(fixture);

    expect(tela.querySelector('[role="alert"]')?.textContent).toContain(
      'Ya existe un usuario con ese correo.',
    );
  });

  it('desativar pede confirmação e mostra na linha a recusa do último admin', async () => {
    const fixture = await abrir();

    botao(linha(fixture, 1), 'Desactivar').click();
    await atualizar(fixture);
    expect(linha(fixture, 1).textContent).toContain('¿Desactivar a Marta?');
    http.expectNone({ method: 'POST' });

    botao(linha(fixture, 1), 'Sí, desactivar').click();
    http
      .expectOne({ method: 'POST', url: '/api/usuarios/1/desativar' })
      .flush(
        { detail: 'No se puede desactivar al último administrador activo.' },
        { status: 409, statusText: 'Conflict' },
      );
    await atualizar(fixture);

    expect(linha(fixture, 1).querySelector('[role="alert"]')?.textContent).toContain(
      'último administrador activo',
    );
  });

  it('cancelar a confirmação volta aos botões sem chamar a API', async () => {
    const fixture = await abrir();

    botao(linha(fixture, 2), 'Desactivar').click();
    await atualizar(fixture);
    botao(linha(fixture, 2), 'Cancelar').click();
    await atualizar(fixture);

    expect(botao(linha(fixture, 2), 'Desactivar')).toBeTruthy();
  });

  it('a senha provisória aparece uma vez, só na linha da pessoa, e some ao confirmar', async () => {
    const fixture = await abrir();

    botao(linha(fixture, 2), 'Nueva contraseña').click();
    await atualizar(fixture);
    botao(linha(fixture, 2), 'Sí, crear').click();
    http
      .expectOne({ method: 'POST', url: '/api/usuarios/2/senha-provisoria' })
      .flush({ senha: 'abcd-efgh-jkmn' });
    await atualizar(fixture);

    expect(linha(fixture, 2).querySelector('[data-testid="senha-provisoria"]')?.textContent).toBe(
      'abcd-efgh-jkmn',
    );
    expect(linha(fixture, 1).querySelector('[data-testid="senha-provisoria"]')).toBeNull();

    botao(linha(fixture, 2), 'Ya la he anotado').click();
    await atualizar(fixture);
    expect(fixture.nativeElement.textContent).not.toContain('abcd-efgh-jkmn');
  });

  it('trocar o perfil manda o outro perfil e recarrega', async () => {
    const fixture = await abrir();

    botao(linha(fixture, 2), 'Hacer administrador').click();
    const requisicao = http.expectOne({ method: 'PUT', url: '/api/usuarios/2/perfil' });
    expect(requisicao.request.body).toEqual({ perfil: 'Admin' });
    requisicao.flush({ ...rosa, perfil: 'Admin' });
    http.expectOne('/api/usuarios').flush([marta, { ...rosa, perfil: 'Admin' }, antigo]);
    await atualizar(fixture);

    expect(botao(linha(fixture, 2), 'Pasar a producción')).toBeTruthy();
  });

  it('reativar chama a API', async () => {
    const fixture = await abrir();

    botao(linha(fixture, 3), 'Reactivar').click();
    http
      .expectOne({ method: 'POST', url: '/api/usuarios/3/reativar' })
      .flush({ ...antigo, ativo: true });
    http.expectOne('/api/usuarios').flush([marta, rosa, { ...antigo, ativo: true }]);
    await atualizar(fixture);

    expect(linha(fixture, 3).textContent).not.toContain('desactivado');
  });

  it('a barra mostra o nome, o link da senha e, para o admin, Gestión à vista, com Usuarios dentro', () => {
    const casca = TestBed.createComponent(Casca);
    casca.detectChanges();
    const tela = casca.nativeElement as HTMLElement;

    expect(tela.querySelector('.usuario')?.textContent).toBe('Marta');
    expect(tela.querySelector('a[href="/contrasena"]')).not.toBeNull();
    expect(tela.querySelector('a[href="/gestion"]')?.textContent).toContain('Gestión');

    const gestao = TestBed.createComponent(Gestao);
    gestao.detectChanges();
    expect(
      (gestao.nativeElement as HTMLElement).querySelector('a[href="/gestion/usuarios"]'),
    ).not.toBeNull();
  });

  describe('Cambiar contraseña', () => {
    async function abrirTroca(): Promise<{
      fixture: ComponentFixture<TrocarSenha>;
      tela: HTMLElement;
    }> {
      const fixture = TestBed.createComponent(TrocarSenha);
      fixture.detectChanges();
      await atualizar(fixture);
      return { fixture, tela: fixture.nativeElement as HTMLElement };
    }

    function preencher(tela: HTMLElement, atual: string, nova: string, repetida: string): void {
      escrever(tela, 'Contraseña actual', atual);
      escrever(tela, 'Contraseña nueva', nova);
      escrever(tela, 'Repita la contraseña nueva', repetida);
    }

    it('senhas novas diferentes avisam sem chamar a API', async () => {
      const { fixture, tela } = await abrirTroca();

      preencher(tela, 'la de antes larga', 'una frase nueva', 'una frase distinta');
      botao(tela, 'Cambiar contraseña').click();
      await atualizar(fixture);

      expect(tela.querySelector('[role="alert"]')?.textContent).toContain('no coinciden');
      http.expectNone('/api/auth/senha');
    });

    it('troca a senha e confirma', async () => {
      const { fixture, tela } = await abrirTroca();

      preencher(tela, 'la de antes larga', 'una frase nueva', 'una frase nueva');
      botao(tela, 'Cambiar contraseña').click();
      const requisicao = http.expectOne({ method: 'POST', url: '/api/auth/senha' });
      expect(requisicao.request.body).toEqual({
        senhaAtual: 'la de antes larga',
        novaSenha: 'una frase nueva',
      });
      requisicao.flush(null, { status: 204, statusText: 'No Content' });
      await atualizar(fixture);

      expect(tela.querySelector('[role="status"]')?.textContent).toContain('Contraseña cambiada');
    });

    it('mostra o erro da API', async () => {
      const { fixture, tela } = await abrirTroca();

      preencher(tela, 'errada pero larga', 'una frase nueva', 'una frase nueva');
      botao(tela, 'Cambiar contraseña').click();
      http
        .expectOne('/api/auth/senha')
        .flush(
          { detail: 'La contraseña actual no es correcta.' },
          { status: 400, statusText: 'Bad Request' },
        );
      await atualizar(fixture);

      expect(tela.querySelector('[role="alert"]')?.textContent).toContain(
        'La contraseña actual no es correcta.',
      );
    });
  });
});
