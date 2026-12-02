/**
 * As palavras da fábrica em espanhol, com o equivalente em português, só para a busca: quem digita "morango"
 * acha "Fresa". Os nomes continuam em espanhol no banco e no relatório. Chave e valores sem acento e em
 * minúsculas (a busca compara assim). Ingrediente novo com palavra que não está aqui é achado pelo nome em
 * espanhol; para achar em português, é só acrescentar uma linha.
 */
export const GLOSSARIO: Record<string, string[]> = {
  agua: ['agua'],
  azucar: ['acucar'],
  leche: ['leite'],
  polvo: ['po'],
  condensada: ['condensado'],
  limon: ['limao'],
  vainilla: ['baunilha'],
  blanco: ['branco'],
  fresa: ['morango'],
  mango: ['manga'],
  pina: ['abacaxi'],
  sandia: ['melancia'],
  hierbabuena: ['hortela'],
  pulpa: ['polpa'],
  maracuya: ['maracuja'],
  bosque: ['vermelhas'],
  yogur: ['iogurte'],
  rallado: ['ralado'],
  galleta: ['biscoito', 'bolacha'],
  cacahuete: ['amendoim'],
  dulce: ['doce'],
  pistacho: ['pistache'],
  trozos: ['pedacos'],
  cacao: ['cacau'],
  queso: ['queijo'],
  untar: ['cremoso'],
  guayaba: ['goiaba', 'goiabada'],
  nata: ['creme'],
  palo: ['palito'],
  envoltorio: ['embalagem'],
  caja: ['caixa'],
  grasse: ['gordura'],
  fruta: ['fruta'],
  frutas: ['frutas'],
};
