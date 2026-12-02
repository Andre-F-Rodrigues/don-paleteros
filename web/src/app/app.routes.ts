import { Routes } from '@angular/router';
import { Entrada } from './cadastros/entrada';
import { Fornecedores } from './cadastros/fornecedores';
import { Ingredientes } from './cadastros/ingredientes';
import { ReceitaDetalheTela } from './cadastros/receita-detalhe';
import { EditorDeReceita } from './cadastros/receita-editor';
import { ReceitasLista } from './cadastros/receitas-lista';
import { Casca } from './casca/casca';
import { Entrar } from './entrar/entrar';
import { Gestao } from './gestao/gestao';
import { Fechar } from './producao/fechar';
import { Hoje } from './producao/hoje';
import { Leva } from './producao/leva';
import { NovoSabor } from './producao/novo-sabor';
import { Registros } from './producao/registros';
import { adminGuard } from './sessao/admin.guard';
import { sessaoGuard } from './sessao/sessao.guard';
import { TrocarSenha } from './usuarios/trocar-senha';
import { Usuarios } from './usuarios/usuarios';

// O "title" de cada rota é a chave em textos().titulos: o TituloNoIdioma monta o título da aba no idioma escolhido.
export const routes: Routes = [
  { path: 'entrar', component: Entrar, title: 'entrar' },
  {
    path: '',
    component: Casca,
    canActivate: [sessaoGuard],
    children: [
      { path: '', component: Hoje, title: 'hoy' },
      { path: 'sabores/nuevo', component: NovoSabor, title: 'nuevoSabor' },
      { path: 'sabores/:numero', component: Leva, title: 'tanda' },
      { path: 'cerrar', component: Fechar, title: 'cerrar' },
      { path: 'registros', component: Registros, title: 'registros' },
      { path: 'entrada', component: Entrada, title: 'entrada' },
      { path: 'contrasena', component: TrocarSenha, title: 'contrasena' },
      {
        path: 'gestion',
        canActivate: [adminGuard],
        children: [
          { path: '', component: Gestao, title: 'gestion' },
          { path: 'ingredientes', component: Ingredientes, title: 'ingredientes' },
          {
            path: 'proveedores',
            component: Fornecedores,
            title: 'proveedores',
          },
          { path: 'recetas', component: ReceitasLista, title: 'recetas' },
          {
            path: 'recetas/nueva',
            component: EditorDeReceita,
            title: 'nuevaReceta',
          },
          { path: 'recetas/:id', component: ReceitaDetalheTela, title: 'receta' },
          {
            path: 'recetas/:id/nueva-version',
            component: EditorDeReceita,
            title: 'nuevaVersion',
          },
          { path: 'usuarios', component: Usuarios, title: 'usuarios' },
        ],
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
