import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ehAdmin } from '../sessao/admin.guard';
import { SessaoService } from '../sessao/sessao.service';
import { textos } from '../idioma/idioma';
import { TrocaDeIdioma } from '../idioma/troca-de-idioma';
import { Icone, NomeDoIcone } from './icone';

interface ItemDoMenu {
  rota: string;
  nome: string;
  icone: NomeDoIcone;
  exato: boolean;
}

/**
 * A moldura de todas as telas depois do login. No celular, a navegação fica embaixo, ao alcance do polegar;
 * do tablet deitado para cima, numa coluna à esquerda. Sempre ícone com o nome escrito, nada escondido em menu.
 * "Gestión" só aparece para o admin.
 */
@Component({
  selector: 'app-casca',
  imports: [RouterLink, RouterLinkActive, RouterOutlet, Icone, TrocaDeIdioma],
  template: `
    <div class="casca">
      @let t = textos().menu;
      <header class="topo">
        <div class="linha-topo">
          <a class="marca" routerLink="/">Don Paleteros</a>
          <span class="espaco"></span>
          <a class="conta" routerLink="/contrasena">{{ t.contrasena }}</a>
          <button class="conta" type="button" (click)="sair()">{{ t.salir }}</button>
        </div>
        <div class="linha-idioma"><app-troca-de-idioma [escura]="true" /></div>
      </header>

      <nav class="navegacao" [attr.aria-label]="t.principal">
        <a class="marca-lateral" routerLink="/">Don<br />Paleteros</a>
        @for (item of itens(); track item.rota) {
          <a
            class="item"
            [routerLink]="item.rota"
            routerLinkActive="ativo"
            [routerLinkActiveOptions]="{ exact: item.exato }"
            ariaCurrentWhenActive="page"
            [attr.data-testid]="'menu-' + item.icone"
          >
            <app-icone [nome]="item.icone" />
            <span>{{ item.nome }}</span>
          </a>
        }
        <div class="conta-lateral">
          <span class="usuario">{{ sessao.usuario()?.nome }}</span>
          <app-troca-de-idioma [escura]="true" [vertical]="true" />
          <a class="item" routerLink="/contrasena" routerLinkActive="ativo">
            <app-icone nome="contrasena" />
            <span>{{ t.contrasena }}</span>
          </a>
          <button class="item" type="button" (click)="sair()">
            <app-icone nome="salir" />
            <span>{{ t.salir }}</span>
          </button>
        </div>
      </nav>

      <main class="conteudo">
        <router-outlet />
      </main>
    </div>
  `,
  styles: `
    a,
    button {
      font: inherit;
      color: inherit;
      text-decoration: none;
    }
    button {
      background: none;
      border: 0;
      cursor: pointer;
    }

    /* Celular e tablet em pé: barra em cima (rola com a página, para não ocupar a tela), navegação fixa embaixo. */
    .topo {
      padding: 0 8px 10px 16px;
      background: var(--dp-verde);
      color: var(--dp-branco);
    }
    .linha-topo {
      display: flex;
      align-items: center;
      gap: 4px;
      min-height: 56px;
    }
    .linha-idioma {
      display: flex;
      justify-content: flex-end;
    }
    .marca {
      font-weight: 700;
      font-size: 1.125rem;
      color: var(--dp-madeira);
    }
    .espaco {
      flex: 1;
    }
    .conta {
      display: inline-flex;
      align-items: center;
      min-height: 48px;
      padding: 0 12px;
      border-radius: 10px;
      font-size: 1rem;
    }
    .conta:hover {
      background: rgb(255 255 255 / 0.12);
    }
    .topo :focus-visible {
      outline-color: var(--dp-madeira);
    }

    .navegacao {
      position: fixed;
      inset: auto 0 0 0;
      z-index: 2;
      display: flex;
      background: var(--dp-branco);
      border-top: 1.5px solid var(--dp-borda);
      padding-bottom: env(safe-area-inset-bottom);
    }
    .marca-lateral,
    .conta-lateral {
      display: none;
    }
    .item {
      flex: 1;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 2px;
      min-height: 64px;
      font-size: 0.95rem;
      color: var(--dp-texto-suave);
      border-top: 4px solid transparent;
    }
    .item.ativo {
      color: var(--dp-verde);
      font-weight: 700;
      border-top-color: var(--dp-verde);
      background: var(--dp-verde-claro);
    }

    .conteudo {
      max-width: 1120px;
      margin: 0 auto;
      padding: 16px 16px calc(96px + env(safe-area-inset-bottom));
    }

    /* Tablet deitado e computador: coluna à esquerda com a marca, a navegação e a conta. */
    @media (min-width: 840px) {
      .casca {
        display: grid;
        grid-template-columns: 136px minmax(0, 1fr);
        min-height: 100%;
      }
      .topo {
        display: none;
      }
      .navegacao {
        position: sticky;
        top: 0;
        height: 100vh;
        box-sizing: border-box;
        flex-direction: column;
        gap: 4px;
        padding: 16px 10px;
        border-top: 0;
        background: var(--dp-verde);
        color: var(--dp-branco);
      }
      .navegacao :focus-visible {
        outline-color: var(--dp-madeira);
      }
      .marca-lateral {
        display: block;
        margin: 4px 6px 20px;
        font-weight: 700;
        font-size: 1.125rem;
        line-height: 1.15;
        color: var(--dp-madeira);
      }
      .item {
        flex: 0 0 auto;
        min-height: 76px;
        border-top: 0;
        border-radius: 12px;
        color: rgb(255 255 255 / 0.85);
      }
      .item:hover {
        background: rgb(255 255 255 / 0.1);
      }
      .item.ativo {
        color: var(--dp-verde);
        background: var(--dp-madeira);
      }
      .conta-lateral {
        display: flex;
        flex-direction: column;
        gap: 4px;
        margin-top: auto;
      }
      .usuario {
        font-size: 0.85rem;
        padding: 0 6px 4px;
        overflow-wrap: anywhere;
        color: rgb(255 255 255 / 0.75);
      }
      .conteudo {
        width: 100%;
        box-sizing: border-box;
        padding: 32px 32px 48px;
      }
    }
  `,
})
export class Casca {
  protected readonly textos = textos;
  protected readonly sessao = inject(SessaoService);
  private readonly admin = ehAdmin();
  private readonly router = inject(Router);

  protected itens(): ItemDoMenu[] {
    const itens: ItemDoMenu[] = [
      { rota: '/', nome: this.textos().menu.hoy, icone: 'hoy', exato: true },
      { rota: '/entrada', nome: this.textos().menu.entrada, icone: 'entrada', exato: false },
      { rota: '/registros', nome: this.textos().menu.registros, icone: 'registros', exato: false },
    ];
    if (this.admin()) {
      itens.push({
        rota: '/gestion',
        nome: this.textos().menu.gestion,
        icone: 'gestion',
        exato: false,
      });
    }

    return itens;
  }

  protected sair(): void {
    this.sessao.sair().subscribe({ complete: () => void this.router.navigate(['/entrar']) });
  }
}
