import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, UrlTree, provideRouter } from '@angular/router';
import { Observable, firstValueFrom, isObservable } from 'rxjs';
import { sessaoGuard } from './sessao.guard';
import { sessaoInterceptor } from './sessao.interceptor';
import { SessaoService } from './sessao.service';

describe('Sessão', () => {
  let http: HttpTestingController;
  let sessao: SessaoService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([sessaoInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    sessao = TestBed.inject(SessaoService);
  });

  afterEach(() => http.verify());

  it('entrar guarda o usuário que a API devolveu', async () => {
    const resposta = firstValueFrom(sessao.entrar('mae@example.com', 'frase-longa-de-teste'));
    const requisicao = http.expectOne('/api/auth/login');
    expect(requisicao.request.body).toEqual({ email: 'mae@example.com', senha: 'frase-longa-de-teste' });
    requisicao.flush({ email: 'mae@example.com', nome: 'Rosa', perfis: ['Admin'] });

    await resposta;
    expect(sessao.usuario()?.email).toBe('mae@example.com');
  });

  it('carregar sem sessão devolve nulo em vez de erro', async () => {
    const resposta = firstValueFrom(sessao.carregar());
    http.expectOne('/api/auth/eu').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(await resposta).toBeNull();
    expect(sessao.usuario()).toBeNull();
  });

  it('o guard manda para o login quando não há sessão', async () => {
    const resultado = TestBed.runInInjectionContext(() => sessaoGuard({} as never, {} as never));
    const final = isObservable(resultado) ? firstValueFrom(resultado as Observable<boolean | UrlTree>) : Promise.resolve(resultado);
    http.expectOne('/api/auth/eu').flush(null, { status: 401, statusText: 'Unauthorized' });

    const destino = await final;
    expect(destino).toBeInstanceOf(UrlTree);
    expect(TestBed.inject(Router).serializeUrl(destino as UrlTree)).toBe('/entrar');
  });

  it('o guard deixa passar quem já está logado, sem chamar a API', async () => {
    sessao.usuario.set({ email: 'mae@example.com', nome: 'Rosa', perfis: ['Producao'] });

    const resultado = TestBed.runInInjectionContext(() => sessaoGuard({} as never, {} as never));

    expect(await (isObservable(resultado) ? firstValueFrom(resultado) : Promise.resolve(resultado))).toBe(true);
  });

  it('um 401 de outra rota esquece a sessão e vai para o login', async () => {
    sessao.usuario.set({ email: 'mae@example.com', nome: 'Rosa', perfis: ['Producao'] });
    const router = TestBed.inject(Router);
    const navegar = vi.spyOn(router, 'navigate').mockReturnValue(Promise.resolve(true));

    const chamada = firstValueFrom(TestBed.inject(HttpClient).get('/api/producao/hoje')).catch(() => 'falhou');
    http.expectOne('/api/producao/hoje').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(await chamada).toBe('falhou');
    expect(sessao.usuario()).toBeNull();
    expect(navegar).toHaveBeenCalledWith(['/entrar']);
  });

  it('o 401 do próprio login não tira ninguém da tela', async () => {
    const router = TestBed.inject(Router);
    const navegar = vi.spyOn(router, 'navigate');

    const chamada = firstValueFrom(sessao.entrar('mae@example.com', 'errada')).catch(() => 'falhou');
    http.expectOne('/api/auth/login').flush({ detail: 'Email ou senha incorretos.' }, { status: 401, statusText: 'Unauthorized' });

    expect(await chamada).toBe('falhou');
    expect(navegar).not.toHaveBeenCalled();
  });
});
