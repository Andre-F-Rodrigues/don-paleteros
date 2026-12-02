import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { textos } from '../idioma/idioma';

/** A entrada da Gestión: as quatro áreas do admin, à vista, em vez de um menu que abre. */
@Component({
  selector: 'app-gestao',
  imports: [RouterLink],
  template: `
    @let t = textos().gestion;
    <h1>{{ t.titulo }}</h1>
    <div class="areas">
      @for (area of areas; track area.rota) {
        @let texto = t.areas[area.chave];
        <a class="area" [routerLink]="area.rota">
          <strong>{{ texto.nome }}</strong>
          <span>{{ texto.descricao }}</span>
        </a>
      }
    </div>
  `,
  styles: `
    h1 {
      font-size: 1.75rem;
      margin: 0 0 16px;
    }
    .areas {
      display: grid;
      gap: 12px;
      grid-template-columns: repeat(auto-fill, minmax(min(100%, 280px), 1fr));
    }
    .area {
      display: flex;
      flex-direction: column;
      gap: 4px;
      min-height: 96px;
      padding: 18px 20px;
      border: 1.5px solid var(--dp-borda);
      border-radius: var(--dp-raio);
      background: var(--dp-branco);
      color: var(--dp-texto);
      text-decoration: none;
    }
    .area:hover {
      border-color: var(--dp-verde);
    }
    strong {
      font-size: 1.25rem;
    }
    span {
      color: var(--dp-texto-suave);
    }
  `,
})
export class Gestao {
  protected readonly textos = textos;
  protected readonly areas = [
    { rota: '/gestion/recetas', chave: 'recetas' },
    { rota: '/gestion/ingredientes', chave: 'ingredientes' },
    { rota: '/gestion/proveedores', chave: 'proveedores' },
    { rota: '/gestion/usuarios', chave: 'usuarios' },
  ] as const;
}
