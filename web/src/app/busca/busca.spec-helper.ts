/** Para os testes das telas: mexer num app-campo-de-busca como a pessoa mexe (abrir, digitar, tocar na opção). */

function campo(raiz: HTMLElement, rotulo: string): HTMLInputElement {
  const encontrado = raiz.querySelector<HTMLInputElement>(
    `input[role="combobox"][aria-label="${rotulo}"]`,
  );
  if (!encontrado) {
    throw new Error(`Campo de busca "${rotulo}" não encontrado`);
  }

  return encontrado;
}

function opcoes(entrada: HTMLInputElement): HTMLLIElement[] {
  const componente = entrada.closest('app-campo-de-busca');
  return [
    ...(componente?.querySelectorAll<HTMLLIElement>('li[role="option"]:not([aria-disabled])') ??
      []),
  ];
}

/** Abre a lista e, se houver texto, digita. */
export function abrirBusca(
  raiz: HTMLElement,
  detectar: () => void,
  rotulo: string,
  texto?: string,
): void {
  const entrada = campo(raiz, rotulo);
  entrada.dispatchEvent(new Event('focus'));
  if (texto !== undefined) {
    entrada.value = texto;
    entrada.dispatchEvent(new Event('input'));
  }
  detectar();
}

/** O que a lista mostra agora: "nome (detalhe)". */
export function opcoesDaBusca(raiz: HTMLElement, rotulo: string): string[] {
  return opcoes(campo(raiz, rotulo)).map((li) => {
    const nome = li.querySelector('.nome')?.textContent?.trim() ?? '';
    const detalhe = li.querySelector('.detalhe')?.textContent?.trim();
    return detalhe ? `${nome} (${detalhe})` : nome;
  });
}

/** Escolhe pela posição na lista (1 = a primeira) ou pelo nome exato. */
export function escolherNaBusca(
  raiz: HTMLElement,
  detectar: () => void,
  rotulo: string,
  opcao: number | string,
): void {
  abrirBusca(raiz, detectar, rotulo);
  const lista = opcoes(campo(raiz, rotulo));
  const alvo =
    typeof opcao === 'number'
      ? lista[opcao - 1]
      : lista.find((li) => li.querySelector('.nome')?.textContent?.trim() === opcao);
  if (!alvo) {
    throw new Error(`Opção "${opcao}" não encontrada em "${rotulo}"`);
  }

  alvo.dispatchEvent(new MouseEvent('mousedown', { bubbles: true, cancelable: true }));
  detectar();
}

export function textoDaBusca(raiz: HTMLElement, rotulo: string): string {
  return campo(raiz, rotulo).value;
}
