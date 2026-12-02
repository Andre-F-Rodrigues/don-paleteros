import { GLOSSARIO } from './glossario';

export interface OpcaoDeBusca {
  id: number;
  nome: string;
  /** Uma linha menor embaixo do nome (o ingrediente de um produto, por exemplo). Também entra na busca. */
  detalhe?: string;
}

/** Sem acento, sem maiúscula, espaços simples: "  Azúcar " → "azucar". */
export function normalizar(texto: string): string {
  // NFD separa a letra do acento ("ú" → "u" + acento); \p{M} são os acentos soltos.
  return texto.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase().replace(/\s+/g, ' ').trim();
}

/** O texto em que a busca procura: o nome, o detalhe e, com o glossário, o português de cada palavra. */
function ondeProcurar(opcao: OpcaoDeBusca, comGlossario: boolean): string {
  const base = normalizar(`${opcao.nome} ${opcao.detalhe ?? ''}`);
  if (!comGlossario) {
    return base;
  }

  const traducoes = base.split(' ').flatMap((palavra) => GLOSSARIO[palavra] ?? []);
  return [base, ...traducoes].join(' ');
}

/**
 * As opções que batem com o que foi digitado: cada palavra digitada tem de aparecer (em qualquer posição, em
 * espanhol ou, com o glossário, em português). "leite" acha "Leche en polvo" e "Base de leche"; "base lei" acha só
 * "Base de leche". Texto vazio devolve tudo.
 */
export function filtrar(
  opcoes: OpcaoDeBusca[],
  digitado: string,
  comGlossario: boolean,
): OpcaoDeBusca[] {
  const palavras = normalizar(digitado)
    .split(' ')
    .filter((p) => p.length > 0);
  if (palavras.length === 0) {
    return opcoes;
  }

  return opcoes.filter((opcao) => {
    const texto = ondeProcurar(opcao, comGlossario);
    return palavras.every((palavra) => texto.includes(palavra));
  });
}
