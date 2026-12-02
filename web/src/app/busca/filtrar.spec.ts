import { OpcaoDeBusca, filtrar, normalizar } from './filtrar';

const ingredientes: OpcaoDeBusca[] = [
  { id: 1, nome: 'Azúcar' },
  { id: 2, nome: 'Fresa' },
  { id: 3, nome: 'Leche en polvo' },
  { id: 4, nome: 'Leche condensada' },
  { id: 5, nome: 'Base de leche' },
  { id: 6, nome: 'Piña' },
  { id: 7, nome: 'Galleta Oreo' },
  { id: 8, nome: 'Cacahuete' },
];

const nomes = (opcoes: OpcaoDeBusca[]): string[] => opcoes.map((o) => o.nome);

describe('filtrar', () => {
  it('normaliza tirando acento, maiúscula e espaço sobrando', () => {
    expect(normalizar('  Azúcar   Moreno ')).toBe('azucar moreno');
    expect(normalizar('PIÑA')).toBe('pina');
  });

  it('sem texto, devolve tudo', () => {
    expect(filtrar(ingredientes, '  ', true)).toHaveLength(ingredientes.length);
  });

  it('ignora acento e maiúscula: "azucar" e "PINA" acham', () => {
    expect(nomes(filtrar(ingredientes, 'azucar', false))).toEqual(['Azúcar']);
    expect(nomes(filtrar(ingredientes, 'PINA', false))).toEqual(['Piña']);
  });

  it('acha pedaço de palavra, em qualquer posição', () => {
    expect(nomes(filtrar(ingredientes, 'oreo', false))).toEqual(['Galleta Oreo']);
    expect(nomes(filtrar(ingredientes, 'polv', false))).toEqual(['Leche en polvo']);
  });

  it('com o glossário, acha pelo português: "morango" → Fresa, "açúcar" → Azúcar, "amendoim" → Cacahuete', () => {
    expect(nomes(filtrar(ingredientes, 'morango', true))).toEqual(['Fresa']);
    expect(nomes(filtrar(ingredientes, 'açúcar', true))).toEqual(['Azúcar']);
    expect(nomes(filtrar(ingredientes, 'Amendoim', true))).toEqual(['Cacahuete']);
    expect(nomes(filtrar(ingredientes, 'abacaxi', true))).toEqual(['Piña']);
  });

  it('"leite" acha os três com leche; "base leite" só a base', () => {
    expect(nomes(filtrar(ingredientes, 'leite', true))).toEqual([
      'Leche en polvo',
      'Leche condensada',
      'Base de leche',
    ]);
    expect(nomes(filtrar(ingredientes, 'base leite', true))).toEqual(['Base de leche']);
  });

  it('sem o glossário, português não acha (fornecedores e produtos são nomes próprios)', () => {
    expect(filtrar(ingredientes, 'morango', false)).toEqual([]);
  });

  it('procura também no detalhe (o ingrediente de um produto)', () => {
    const produtos: OpcaoDeBusca[] = [
      { id: 100, nome: 'Bote 1kg Pasta 100% Pistacho', detalhe: 'Pasta de pistacho' },
      { id: 101, nome: 'CREMA BASE NATA', detalhe: 'Base de leche' },
    ];

    expect(nomes(filtrar(produtos, 'leite', true))).toEqual(['CREMA BASE NATA']);
  });
});
