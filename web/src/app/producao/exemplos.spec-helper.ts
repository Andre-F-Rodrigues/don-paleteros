import { DiaProducao, SaborProduzido } from '../api/modelos';

// Dados de exemplo para os testes das telas da produção.

export const configuracao = {
  equipamentos: ['Cámara', 'Arcón', 'Nevera'],
  limpeza: ['Mesas'],
  pasteurizacaoPadrao: '45 min, 85 °C',
};

export function sabor(campos: Partial<SaborProduzido> = {}): SaborProduzido {
  return {
    numero: 1,
    receitaId: 10,
    nomeReceita: 'Coco',
    versaoReceita: 1,
    pasteuriza: true,
    quantidadeDeReceitas: 5,
    rendimentoPrevisto: 150,
    quantidadeProduzida: null,
    status: 'EmAndamento',
    pasteurizacao: 'Pendente',
    motivoSemPasteurizacao: null,
    statusPh: 'NaoSeAplica',
    ph: null,
    justificativaPh: null,
    lotes: [
      {
        ingredienteId: 1,
        ingrediente: 'Agua',
        loteMateriaPrimaId: null,
        codigo: null,
        validade: null,
        semLote: true,
        foraDaOrdemSugerida: false,
      },
      {
        ingredienteId: 2,
        ingrediente: 'Leche en polvo',
        loteMateriaPrimaId: 7,
        codigo: '380797',
        validade: '02/06/2027',
        semLote: false,
        foraDaOrdemSugerida: false,
      },
    ],
    ...campos,
  };
}

export function dia(campos: Partial<DiaProducao> = {}): DiaProducao {
  return {
    id: 1,
    data: '2026-11-12',
    codigoLote: 'L316',
    validadeProduto: '11/2027',
    status: 'Aberto',
    temperaturas: [
      { equipamento: 'Cámara', celsius: -19.5 },
      { equipamento: 'Arcón', celsius: -26 },
      { equipamento: 'Nevera', celsius: 4 },
    ],
    materiais: [
      {
        ingredienteId: 90,
        ingrediente: 'Palito',
        loteMateriaPrimaId: 7,
        codigo: 'BSE 25-5337/035',
        validade: '12/2029',
        semLote: false,
        foraDaOrdemSugerida: false,
      },
    ],
    sabores: [],
    itensLimpos: [],
    alertas: ['Embalaje sin lote registrado.'],
    ...campos,
  };
}
