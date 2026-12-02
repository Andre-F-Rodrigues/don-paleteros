import { Categoria } from '../api/modelos';

// Os nomes que aparecem na tela (categorias, etapas, unidades, meses) estão nos dicionários de idioma/.

/** O mínimo que a fábrica pediu para um motivo ou uma justificativa (o mesmo da API). */
export const MINIMO_DA_JUSTIFICATIVA = 20;

/** O limite do manual de elaboração deles (o mesmo da API). */
export const PH_MAXIMO = 5.5;

export const ORDEM_DAS_CATEGORIAS: Categoria[] = [
  'Frutas',
  'Recheadas',
  'Especiais',
  'SemAcucar',
  'Outros',
];

/** O teclado do tablet pode ter vírgula ou ponto: "5,8" e "5.8" valem igual. */
export function lerNumero(texto: string | null | undefined): number {
  const limpo = (texto ?? '').trim().replace(',', '.');
  return limpo === '' ? Number.NaN : Number(limpo);
}
