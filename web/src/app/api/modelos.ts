// Os contratos da API que a tela usa. Os nomes seguem o JSON da API (em português),
// e só a interface com o usuário é em espanhol.

export interface UsuarioLogado {
  email: string;
  nome: string;
  perfis: string[];
}

export type Perfil = 'Admin' | 'Producao';

export interface Usuario {
  id: number;
  nome: string;
  email: string;
  perfil: Perfil;
  ativo: boolean;
}

export interface CriarUsuarioRequest {
  nome: string;
  email: string;
  perfil: Perfil;
  senha: string;
}

export interface ConfiguracaoProducao {
  equipamentos: string[];
  limpeza: string[];
  pasteurizacaoPadrao: string;
}

export interface Temperatura {
  equipamento: string;
  celsius: number;
}

export interface LoteUsado {
  ingredienteId: number;
  ingrediente: string;
  loteMateriaPrimaId: number | null;
  codigo: string | null;
  validade: string | null;
  semLote: boolean;
  foraDaOrdemSugerida: boolean;
}

export type StatusPasteurizacao = 'NaoSeAplica' | 'Pendente' | 'Feita' | 'NaoFeita';

export type StatusPh = 'NaoSeAplica' | 'Pendente' | 'Medido' | 'NaoMedido';

export interface SaborProduzido {
  numero: number;
  receitaId: number;
  nomeReceita: string;
  versaoReceita: number;
  pasteuriza: boolean;
  quantidadeDeReceitas: number;
  rendimentoPrevisto: number;
  quantidadeProduzida: number | null;
  status: 'EmAndamento' | 'Finalizado';
  pasteurizacao: StatusPasteurizacao;
  motivoSemPasteurizacao: string | null;
  statusPh: StatusPh;
  ph: number | null;
  justificativaPh: string | null;
  lotes: LoteUsado[];
}

export interface DiaProducao {
  id: number;
  data: string;
  codigoLote: string;
  validadeProduto: string;
  status: 'Aberto' | 'Fechado';
  temperaturas: Temperatura[];
  materiais: LoteUsado[];
  sabores: SaborProduzido[];
  itensLimpos: string[];
  alertas: string[];
}

export interface DiaResumo {
  id: number;
  data: string;
  codigoLote: string;
  status: 'Aberto' | 'Fechado';
  sabores: number;
}

export interface Hoje {
  data: string;
  dia: DiaProducao | null;
}

export interface AbrirDiaRequest {
  data?: string;
  temperaturas: Temperatura[];
}

// --- Receitas e preparo ---

export type Categoria = 'Frutas' | 'Recheadas' | 'Especiais' | 'SemAcucar' | 'Outros';

export type Unidade = 'Grama' | 'Mililitro' | 'Unidade';

export interface ReceitaResumo {
  id: number;
  nome: string;
  categoria: Categoria;
  ativa: boolean;
  versaoAtiva: number;
  rendimentoPorReceita: number;
  pasteuriza: boolean;
}

export interface LoteDisponivel {
  id: number;
  codigo: string;
  validadeTexto: string;
  dataEntrada: string;
  produto: string;
  fornecedor: string;
}

export interface PreparoItem {
  ingredienteId: number;
  ingrediente: string;
  unidade: Unidade;
  etapa: 'Massa' | 'Recheio' | 'Decoracao';
  quantidade: number;
}

export interface PreparoLotes {
  ingredienteId: number;
  ingrediente: string;
  exigeLote: boolean;
  loteSugeridoId: number | null;
  disponiveis: LoteDisponivel[];
}

export interface Preparo {
  receitaId: number;
  receita: string;
  versao: number;
  pasteuriza: boolean;
  quantidadeDeReceitas: number;
  rendimentoPrevisto: number;
  itens: PreparoItem[];
  lotes: PreparoLotes[];
}

// --- Cadastros da matéria-prima ---

export type TipoIngrediente = 'Receita' | 'MaterialDoDia';

export interface Fornecedor {
  id: number;
  nome: string;
}

export interface Ingrediente {
  id: number;
  nome: string;
  unidade: Unidade;
  exigeLote: boolean;
  tipo: TipoIngrediente;
}

export interface Produto {
  id: number;
  fornecedorId: number;
  ingredienteId: number;
  descricao: string;
}

/** Sem `dia`, a caducidad é só mês e ano e vale até o fim do mês. */
export interface Validade {
  ano: number;
  mes: number;
  dia: number | null;
}

export interface CriarLoteRequest {
  produtoId: number;
  codigo: string;
  validade: Validade;
  dataEntrada: string;
}

export interface Lote {
  id: number;
  produtoId: number;
  codigo: string;
  validadeTexto: string;
  dataEntrada: string;
  esgotadoEm: string | null;
}

// --- Receitas (cadastro) ---

export type Etapa = 'Massa' | 'Recheio' | 'Decoracao';

export interface ItemDaVersao {
  ingredienteId: number;
  ingrediente: string;
  unidade: Unidade;
  etapa: Etapa;
  quantidade: number;
}

export interface VersaoDaReceita {
  numero: number;
  ativa: boolean;
  rendimentoPorReceita: number;
  pasteuriza: boolean;
  criadaEm: string;
  motivo: string | null;
  itens: ItemDaVersao[];
}

export interface ReceitaDetalhe {
  id: number;
  nome: string;
  categoria: Categoria;
  ativa: boolean;
  versoes: VersaoDaReceita[];
}

export interface ItemReceitaRequest {
  ingredienteId: number;
  quantidade: number;
  etapa: Etapa;
}

export interface CriarReceitaRequest {
  nome: string;
  categoria: Categoria;
  rendimentoPorReceita: number;
  pasteuriza: boolean;
  itens: ItemReceitaRequest[];
}

export interface NovaVersaoRequest {
  rendimentoPorReceita: number;
  pasteuriza: boolean;
  itens: ItemReceitaRequest[];
  motivo: string | null;
}

export interface IniciarSaborRequest {
  receitaId: number;
  quantidadeDeReceitas: number;
  lotes: { ingredienteId: number; loteId: number }[];
}
